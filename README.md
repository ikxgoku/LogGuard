# LogGuard

[Español](README.es.md) · [Download web ZIP](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip) · [Windows 0.2](https://github.com/ikxgoku/LogGuard/releases/tag/v0.3.1) · [Five-minute exercise](docs/workshop/README.md)

[![Checks](https://github.com/ikxgoku/LogGuard/actions/workflows/checks.yml/badge.svg?branch=main)](https://github.com/ikxgoku/LogGuard/actions/workflows/checks.yml) [MIT license](LICENSE) · [Contribute](CONTRIBUTING.md)

**Five failed sign-ins. Then a success. Would you recognize the sixth attempt?**

LogGuard turns Windows and Linux SSH sign-in logs into a timeline you can review offline. Try it in English or Spanish with 19 fictional events. You can follow the whole case without sharing a log or entering a password.

![LogGuard sample result with 19 events. One high-risk timeline shows five failures and a successful sign-in. One medium-risk alert remains.](docs/example-en.png)

## Try the case

1. [Download the web ZIP](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Web-0.3.1.zip), extract it and open **LogGuard-EN.html** in a modern browser. No server or installation is needed.
2. Select **Open PC Security → View example**. Look for one high-risk and one medium-risk alert.
3. Filter by source `192.0.2.15`. The six events for the sample account `demo` end in a successful sign-in at **10:04:10 UTC**. Switch to `198.51.100.8` and compare.

Why is the second alert medium? In [mixed.log](samples/mixed.log), the successes involve a different account or source. A success only raises risk for a matching sequence. [See all three examples](samples).

Teaching a class? [The five-minute exercise](docs/workshop/README.md) includes three short questions, an illustration and an answer key.

## What raises an alert?

LogGuard groups events by account, origin and destination computer when available. Five failures in a rolling five-minute window trigger a medium alert. A matching success within five minutes of the latest failure raises it to high. A success resets the count.

A stale saved password can produce a similar pattern. Check the time and account before drawing conclusions. Missing logs or limited permissions can hide activity. An IP filter searches loaded events only.

| Edition | What you can do |
| --- | --- |
| [Web 0.3.1](Windows/web/README.md) | Open Windows Security XML, timestamped OpenSSH logs or a [simple CSV](samples/suspicious.log) up to 32 MB. Export selected results as JSON. |
| [Windows 0.2](Windows/README.md) | [Download the unsigned test build](https://github.com/ikxgoku/LogGuard/releases/download/v0.3.1/LogGuard-Windows-0.2.zip) or compile the Spanish app. Keep Windows protections enabled. Review local events 4624 and 4625 from the last 24 hours on demand, with your current permissions. |
| [Python launcher](Revisar.py) | Run `python Revisar.py` with Python 3.10+ on Windows or Linux. Confirm the local review to create a private HTML report. |
| [TCP rules](auditoria_tcp) | Validate example settings with `python auditoria_tcp/comprobar.py`. This prototype only checks the format of the rules. |

**Accounts and Access** is a guided checklist. You inspect sessions and permissions in the official service yourself. The **web hardening audit is a simulation** using [fictional findings](Windows/web/audit-example.json). It cannot inspect your device.

## Privacy and verification

Only review data you own or have permission to use. Both standalone web editions process files locally. Their content security policy blocks network requests. You can [run the browser tests](CONTRIBUTING.md#tests) with fictional inputs.

**Keep reports private.** They may contain account names, addresses, device names and timestamps. Use an unsynced folder and keep real data out of issues and pull requests. See [SECURITY.md](SECURITY.md).

## Help improve LogGuard

Try the two filters above. If an alert is confusing, [tell us which wording you would change](https://github.com/ikxgoku/LogGuard/issues/new/choose). A synthetic example for an unsupported log format is also welcome. You can write in English or Spanish.
