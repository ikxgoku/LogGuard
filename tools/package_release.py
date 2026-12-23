"""Package tested editions from a clean checkout, with an explicit file list."""
from hashlib import sha256
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

ROOT = Path(__file__).resolve().parents[1]
WEB = "0.3.1"
WINDOWS = "0.2"
OUTPUT = ROOT / "dist"


def make_zip(name, contents):
    path = OUTPUT / name
    with ZipFile(path, "w", compression=ZIP_DEFLATED) as archive:
        for filename, payload in contents.items():
            archive.writestr(filename, payload)
    with ZipFile(path) as archive:
        if archive.testzip() or archive.namelist() != list(contents):
            raise ValueError(f"Invalid release archive: {name}")
        for filename, payload in contents.items():
            if archive.read(filename) != payload:
                raise ValueError(f"Archive mismatch: {filename}")
    return f"{sha256(path.read_bytes()).hexdigest()}  {name}\n"


def main():
    license_text = (ROOT / "LICENSE").read_bytes()
    web = {}
    for name in ["LogGuard-EN.html", "LogGuard-Modos.html"]:
        html = (ROOT / name).read_bytes()
        if (html.count(b'<script id="local" type="application/json">null</script>') != 1
                or f"Web · v{WEB}".encode() not in html
                or b"connect-src 'none'" not in html):
            raise ValueError(f"Check edition, privacy policy and empty local data in {name}")
        web[name] = html
    web["LICENSE"] = license_text
    desktop = {
        "LogGuard.exe": (ROOT / "Windows/bin/Release/LogGuard.exe").read_bytes(),
        "LEEME.txt": (ROOT / "Windows/LEEME.txt").read_text(encoding="utf-8-sig")
                     .replace("\n", "\r\n").encode("utf-8-sig"),
        "LICENSE": license_text,
    }
    if not desktop["LogGuard.exe"].startswith(b"MZ"):
        raise ValueError("The Windows build is missing or invalid")
    OUTPUT.mkdir(exist_ok=True)
    sums = make_zip(f"LogGuard-Web-{WEB}.zip", web)
    sums += make_zip(f"LogGuard-Windows-{WINDOWS}.zip", desktop)
    (OUTPUT / "SHA256SUMS.txt").write_bytes(sums.encode("ascii"))
    print(sums)


if __name__ == "__main__":
    main()
