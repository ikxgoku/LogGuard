"""Build two self-contained, offline editions from one PC template and local assets."""
import json
from pathlib import Path
from privacy import protect

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent


def read(name):
    return (HERE / name).read_text(encoding="utf-8")


def data(name):
    return json.loads(read(name))


def embed(element_id, value):
    safe = json.dumps(value, ensure_ascii=False).replace("<", r"\u003c")
    return f'<script id="{element_id}" type="application/json">{safe}</script>'


def translate(text, strings):
    for key in sorted(strings, key=len, reverse=True):
        text = text.replace(key, strings[key])
    return text


def build(english):
    template = read(ROOT / "LogGuard.html")
    if '<script id="local" type="application/json">null</script>' not in template:
        raise ValueError("Use the empty PC template without embedded user logs.")
    template = template.replace("<main>", '<main id="pc" hidden>', 1)
    panel = read("modes.html").replace("<!-- HARDENING_PANEL -->", read("hardening.html"))
    modes = read("modes.js")
    if english:
        template = translate(template, data("pc-en.json")).replace('lang="es"', 'lang="en"', 1)
        strings = {**data("account-ui-en.json"), **data("menu-en.json")}
        panel, modes = translate(panel, strings), translate(modes, strings)
        accounts = data("accounts-en.json")
        audit = data("audit-example.json")
        title, back, filename = "Choose a mode", "Modes", "LogGuard-EN.html"
    else:
        template = template.replace("SEGURIDAD DE LA CUENTA", "SEGURIDAD DE MI PC")
        template = template.replace(
            "Elige tu sistema para cargar registros o ejecuta <b>Revisar.py</b> del ZIP para consultar las últimas 24 horas.",
            "Aquí puedes cargar un archivo. La aplicación de Windows consulta las últimas 24 horas con tu permiso."
        )
        accounts = data("accounts-es.json")
        audit = data("auditoria-ejemplo.json")
        title, back, filename = "Elegir modo", "Modos", "LogGuard-Modos.html"
    template = template.replace("<title>LogGuard · Intentos de acceso</title>", f"<title>LogGuard · {title}</title>")
    template = template.replace("<nav>", f'<nav><button id="pcBack">← {back}</button>', 1)
    assets = [panel, embed("catalog", accounts), embed("hardeningData", audit),
              "<script>\n{", read("hardening.js"), modes, "}\n</script>"]
    html = template.replace("</html>", "\n".join(assets) + "\n</html>")
    (ROOT / filename).write_text(protect(html), encoding="utf-8")
    print(filename)


if __name__ == "__main__":
    build(True)
    build(False)
