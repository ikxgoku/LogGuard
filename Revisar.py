"""LogGuard | Lectura puntual de accesos locales. Python 3.10+, sin dependencias."""
import json
import os
import re
import subprocess
import sys
import webbrowser
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent
LIMIT = 10000
SLOT = '<script id="local" type="application/json">null</script>'

# El intervalo se aplica antes del límite. Get-WinEvent devuelve primero lo más reciente.
WIN = r"""
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
try {
    Get-WinEvent -FilterHashtable @{LogName='Security'; Id=4624,4625; StartTime=(Get-Date).AddHours(-24)} -MaxEvents 10001 |
        ForEach-Object { [Console]::WriteLine($_.ToXml()) }
} catch {
    if ($_.FullyQualifiedErrorId -like 'NoMatchingEventsFound*') { exit 3 }
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
"""


def run_local(args):
    result = subprocess.run(args, capture_output=True, timeout=120, text=True,
                            encoding="utf-8-sig", errors="replace")
    if result.returncode == 3 and sys.platform == 'win32':
        raise ValueError("Windows no devolvió eventos 4624 ni 4625. Revisa la auditoría y el periodo.")
    if result.returncode:
        raise ValueError("No se pudo consultar el registro. Comprueba los permisos de lectura. "
                         + result.stderr.strip()[:400])
    return result.stdout, bool(result.stderr.strip())


def windows_xml(raw):
    # Reducir el XML a los campos necesarios. El original nunca se guarda en el reporte.
    events = ET.fromstring("<Events>" + raw + "</Events>")
    out = ET.Element("Events")
    for event in reversed(events[:LIMIT]):
        minimal = ET.SubElement(out, "Event")
        system = ET.SubElement(minimal, "System")
        for field in ("EventID", "EventRecordID", "Computer", "Channel"):
            ET.SubElement(system, field).text = event.findtext("./{*}System/{*}" + field)
        clock = event.find("./{*}System/{*}TimeCreated")
        if clock is not None:
            ET.SubElement(system, "TimeCreated", SystemTime=clock.get("SystemTime", ""))
        data = ET.SubElement(minimal, "EventData")
        for node in event.findall("./{*}EventData/{*}Data"):
            name = node.get("Name")
            if name in {"TargetUserName", "TargetDomainName", "IpAddress", "LogonType"}:
                ET.SubElement(data, "Data", Name=name).text = node.text
    if not len(out):
        raise ValueError("No hay eventos de acceso disponibles.")
    return ET.tostring(out, encoding="unicode"), len(events) > LIMIT


def ssh_text(raw):
    lines = raw.splitlines()
    # Omitir mensajes ajenos a autenticación y cualquier texto posterior al puerto.
    match = re.compile(r"^\S+\s+\S+\s+sshd(?:-session|-auth)?(?:\[\d+\])?:\s+"
                       r"(?:Failed|Accepted) (?:password|publickey|keyboard-interactive(?:/pam)?|none) "
                       r"for (?:invalid user )?\S+ from \S+ port \d+\b")
    attempts = [m[0] for line in lines[-LIMIT:] if (m := match.match(line))]
    if not attempts:
        raise ValueError("No se encontraron eventos SSH compatibles y visibles en las últimas 24 h. "
                         "Revisa si el servicio SSH está activo y si tienes permiso de lectura del diario.")
    return "\n".join(attempts), len(lines) > LIMIT


def collect():
    if sys.platform == "win32":
        ps = Path(os.environ["SystemRoot"]) / "System32/WindowsPowerShell/v1.0/powershell.exe"
        raw, warning = run_local([str(ps), "-NoProfile", "-NonInteractive", "-Command", WIN])
        text, clipped = windows_xml(raw)
    elif sys.platform.startswith("linux"):
        raw, warning = run_local(["journalctl", "--since", "24 hours ago", "--utc", "--no-pager",
                                  "-o", "short-iso-precise", "-t", "sshd", "-t", "sshd-session",
                                  "-t", "sshd-auth", "-n", str(LIMIT + 1)])
        text, clipped = ssh_text(raw)
    else:
        raise ValueError("La consulta automática solo está disponible en Windows y Linux.")
    notes = []
    if clipped:
        notes.append("Revisión parcial. Se usaron solo las 10 000 entradas más recientes.")
    if warning:
        notes.append("El sistema emitió avisos. Es posible que solo tengas acceso a parte del registro.")
    notes.append("La cobertura depende de los permisos, la auditoría y los registros conservados.")
    return text, " ".join(notes)


def make_report(template, text, note, when):
    if template.count(SLOT) != 1:
        raise ValueError("Se necesita el archivo LogGuard.html original del ZIP.")
    payload = json.dumps({"text": text, "note": note,
                          "name": "Últimas 24 h hasta " + when.strftime("%Y-%m-%d %H:%M UTC")})
    # Ningún dato leído del sistema puede cerrar la etiqueta de datos.
    payload = payload.replace("<", r"\u003c").replace(">", r"\u003e").replace("&", r"\u0026")
    return template.replace(SLOT, SLOT.replace("null", payload))


def main():
    print("LogGuard | Revisión local de las últimas 24 horas")
    print("Se leerá Seguridad de Windows o el diario SSH de Linux, solo con tus permisos.")
    print("Se guardará un HTML privado con cuentas, IP y horas en la carpeta reports.")
    print("No compartas esa carpeta. Si está sincronizada, usa otra ubicación local.")
    if input("Pulsa Enter para revisar o escribe N para cancelar: ").strip():
        return
    template = (ROOT / "LogGuard.html").read_text(encoding="utf-8")
    text, note = collect()
    when = datetime.now(timezone.utc)
    report = make_report(template, text, note, when)
    folder = ROOT / "reports"
    folder.mkdir(mode=0o700, exist_ok=True)
    path = folder / when.strftime("LogGuard-%Y%m%d-%H%M%S-%f.html")
    with os.fdopen(os.open(path, os.O_CREAT | os.O_WRONLY | os.O_EXCL, 0o600), "w", encoding="utf-8") as file:
        file.write(report)
    print("Abre el reporte en tu navegador:", path)
    if sys.platform == "win32" or os.geteuid() != 0:
        webbrowser.open(path.as_uri())


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, ET.ParseError, subprocess.TimeoutExpired) as exc:
        print("Sin evaluación. No se puede descartar actividad.", exc)
        print("Puedes abrir LogGuard.html para cargar una exportación de forma manual.")
        if sys.stdin.isatty():
            input("Pulsa Enter para cerrar.")
        sys.exit(1)
