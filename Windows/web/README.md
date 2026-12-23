# LogGuard Web 0.3.1

Open `LogGuard-EN.html` for English or `LogGuard-Modos.html` for Spanish. Each file works on its own in a modern browser, including offline. The Windows executable remains at 0.2 with two modes.

## Try the audit

1. Choose **Start audit**. The example shows eight checks across four categories, including one critical alert, three items to review and four safe results. Each result describes one check on a fictional PC.
2. Filter by category or severity. Expand **Recommended steps** for any finding. **Download JSON** exports the entire sample.
3. Choose **Generate remediation plan** for the full checklist, starting with the critical alert. Mark individual steps and optionally save a TXT copy. **Modes** clears your checkmarks. LogGuard never performs the recommended changes.

The English example uses [audit-example.json](audit-example.json). The app embeds the same data in the HTML at build time. The simulation cannot read your PC or reveal actual keys. **PC Security** still requires a local file in the browser. **Accounts and Access** is a separate guided review. Only open official provider pages when you want to check that account.

## Build and test

In the source archive, keep the original `LogGuard.html` template beside the `Windows` folder. From inside `Windows`, run the following with Python 3.

    python web/build.py

The build writes the two standalone files next to the template. The only optional dependency is Playwright for the automated browser tests. After installing Playwright and Chromium, run the following.

    python tests/test_web.py

The browser tests run offline. The desktop tests are separate. See [Architecture.md](Architecture.md) for the proposed permission flow and summary format for a future local agent.

## Web privacy update 0.3.1

The two web editions use their own offline account guides. Open the official provider app separately if you need to compare its settings. There are no provider links, external assets, or submission forms in the web app. CSS and JavaScript hashes in the CSP are regenerated during the build. Keep exported reports out of cloud-synced folders.

See [the privacy audit in Spanish](Privacy-ES.md). To verify CSP enforcement and local processing in an isolated Chromium context, run the following from the Windows source directory.

    python tests/test_privacy.py
