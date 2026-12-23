# LogGuard · Web interface and local agent

## What works today

- **PC Security** analyzes files you select in the browser. The Windows app can already read the last 24 hours of local Security events on request, subject to your Windows permissions.
- **Accounts and Access** guides you through your provider’s security settings. It has no access to your accounts.
- **Local Attack Surface and Hardening Audit** runs a simulation in the browser. **Start audit** displays fictional findings. It does not inspect your device.

## Proposed desktop integration

The Windows app would display a bundled copy of the web interface using WebView2. A lightweight local agent inside the app would exchange messages with that interface. This design requires no listening port, background service or connection to a remote server.

1. **Approve one review.** A native Windows dialog lists what the agent would read. You can decline, limit the scope or approve once. Project checks require selecting a folder in the Windows file picker. LogGuard never asks for passwords, PINs or verification codes.
2. **Run automatically.** The agent reads only the approved sources using your current permissions. PC Security checks Windows events 4624 and 4625. The audit checks local listeners, firewall, proxy and DNS settings, startup entries and the approved project folder. Accounts and Access stays separate.
3. **Review the summary.** The interface receives a JSON summary and displays recommended actions. It never applies changes. Canceling stops the review and invalidates the request. Leaving the mode clears the results. Each new run requires fresh approval.

## Summary formats

The [example JSON](audit-example.json) uses `version` 1, `mode` set to `local_audit` and `source` set to `simulation`. Each entry in `findings` includes `id`, `category`, `severity`, `title`, `detail` and `recommendations`.

This proposed PC Security message uses fictional counts.

```json
{
  "version": 1,
  "mode": "pc_security",
  "source": "local_agent",
  "requestId": "example-01",
  "windowHours": 24,
  "eventsAnalyzed": 19,
  "failedSignIns": 11,
  "successfulSignIns": 8,
  "alerts": { "high": 1, "medium": 1 },
  "coverage": "partial"
}
```

Partial coverage means some events were unavailable or skipped. An unreadable check should appear as **Not assessed**. A listening port alone cannot establish internet exposure.

## Privacy and trust

Even a summary can reveal activity patterns. Keep it in memory and require an explicit choice to export it. Exclude raw logs, IP addresses, usernames, paths, file contents and secret values.

Only the bundled top-level page may request or cancel a review. Block embedded pages and external navigation from using the bridge. Reject commands, network targets and page-supplied paths. Validate message size, schema and active request ID. Only a response from the trusted agent can establish a live result. A file’s `source` field alone cannot.
