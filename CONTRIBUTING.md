# Contributing to LogGuard

English and Spanish are welcome. Puedes escribir en español. Usa datos inventados y evita compartir registros reales.

## A useful first contribution

Run the built-in example and compare the filters in the [walkthrough](README.md#try-the-case). Report unclear wording, a keyboard navigation problem or a discrepancy between the Spanish and English results. Include the edition, platform, steps, expected behavior and actual behavior. Use only the supplied examples or fictional records.

To add a log fixture, choose a fictional account and a documentation address such as `192.0.2.15` or `2001:db8::15`. Indicate which events should count and why. Never include a production log, real report, token or personal identifier.

## Source layout

- `LogGuard.html` contains the PC template. Keep its embedded local data set to `null`.
- `Windows/web/` contains the mode templates, translations, simulation data and CSP generator. Edit these sources, then rebuild both standalone pages.
- `Windows/src/` implements the Windows desktop app. Its test runner uses invented events.
- `Revisar.py` is the optional local launcher. Running the test suite does not require opening system logs.
- `auditoria_tcp/` only validates local rule files.

## Tests

In the repository root, use Python 3.10 or later. The launcher and rules tests require only the standard library.

```sh
python -m unittest discover -s tests -v
python Windows/web/build.py
cd auditoria_tcp
python comprobar.py
python -m unittest discover -s tests -v
cd ..
```

For browser tests, install the test dependency in a virtual environment. Chromium runs offline during the checks. The tests verify both languages, sample counts, export behavior, mode separation and network restrictions.

```sh
python -m pip install playwright==1.62.0
python -m playwright install chromium
python -m unittest discover -s Windows/tests -p "test_*.py" -v
```

For desktop builds and the C# checks, see the [Windows instructions](Windows/README.md#compilar-y-probar-el-código-fuente). Keep generated binaries out of commits.

## Pull requests

Explain the behavior change, include a reproducible check, and note any coverage limitations. For a web change, include the two rebuilt HTML files. Check that your staged diff contains no personal data. Review the [privacy guidelines](SECURITY.md) before attaching images.

## Release packaging

On Windows, build the Release configuration before running `python tools/package_release.py`. It creates two ZIP files and a checksum list under `dist/`. The source tree does not include built executables. Review the archive contents and keep Windows protections enabled for unsigned builds.

Normal pushes and pull requests run read-only checks. Publishing requires a manual run of **Checks** on `main` with the publish option selected. Both test jobs must pass. Only the release job can write to the repository. It verifies the archives and tags the exact commit tested. For a future version, update the version numbers, filenames and release notes together.
