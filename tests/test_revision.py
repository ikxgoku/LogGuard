"""Pruebas sin consultar el registro del sistema."""
import unittest
from datetime import datetime, timezone
import json
from pathlib import Path
from unittest.mock import patch
import Revisar

ROOT = Path(__file__).resolve().parents[1]


def windows_fixture():
    events = []
    for i in range(6):
        events.append(f"""<Event xmlns="http://schemas.microsoft.com/win/2004/08/events/event">
<System><EventID>{4625 if i < 5 else 4624}</EventID><TimeCreated SystemTime="2026-07-15T10:0{i}:00.1234567Z"/>
<EventRecordID>{i+1}</EventRecordID><Channel>Security</Channel><Computer>PC-DEMO</Computer></System>
<EventData><Data Name="TargetUserName">demo</Data><Data Name="TargetDomainName">PC-DEMO</Data>
<Data Name="IpAddress">::ffff:192.0.2.15</Data><Data Name="LogonType">10</Data>
<Data Name="ProcessName">privado</Data></EventData></Event>""")
    return ''.join(reversed(events))


def linux_fixture():
    return '\n'.join(f"2026-07-15T11:0{i}:00.000001+0000 pc-demo sshd[{200+i}]: Failed password for luz from 2001:db8::9 port 12345 ssh2" for i in range(5))


class TestRevision(unittest.TestCase):
    def test_windows(self):
        text, clipped = Revisar.windows_xml(windows_fixture())
        self.assertNotIn("privado", text)
        self.assertIn("PC-DEMO", text)
        self.assertEqual(text.count("<Event>"), 6)
        self.assertLess(text.find("4625"), text.find("4624"))
        self.assertFalse(clipped)

    def test_unix(self):
        text, clipped = Revisar.ssh_text("irrelevante\n"+linux_fixture())
        self.assertNotIn("irrelevante", text)
        self.assertNotIn("ssh2", text)
        self.assertEqual(len(text.splitlines()), 5)
        self.assertFalse(clipped)

    def test_empty(self):
        for f in [Revisar.windows_xml, Revisar.ssh_text]:
            with self.assertRaises(ValueError):
                f("")

    def test_partial(self):
        with patch.object(Revisar, "LIMIT", 3):
            for f, data in [(Revisar.ssh_text, linux_fixture()), (Revisar.windows_xml, windows_fixture())]:
                self.assertTrue(f(data)[1])

    def test_html(self):
        html = (ROOT/"LogGuard.html").read_text(encoding='utf-8')
        data = "</script><img src=x>"
        result = Revisar.make_report(html, data, "", datetime.now(timezone.utc))
        self.assertNotIn(data, result)
        self.assertEqual(json.loads(result.split('application/json">')[1].split('</script>')[0])['text'], data)
