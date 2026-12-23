"""Comprobaciones de privacidad sin servidor ni tráfico externo.

Desde la carpeta Windows, con Playwright y Chromium instalados:
    python web/build.py
    python tests/test_privacy.py
"""
from contextlib import contextmanager
import json
from pathlib import Path
import shutil
import unittest

from playwright.sync_api import expect, sync_playwright


ROOT = Path(__file__).resolve().parents[2]
EDITIONS = ("LogGuard-Modos.html", "LogGuard-EN.html")
CSV = b"""timestamp,ip,username,status
2026-01-01T11:00:00Z,192.0.2.41,test,FAILED
2026-01-01T11:00:01Z,192.0.2.41,test,FAILED
2026-01-01T11:00:02Z,192.0.2.41,test,FAILED
2026-01-01T11:00:03Z,192.0.2.41,test,FAILED
2026-01-01T11:00:04Z,192.0.2.41,test,FAILED
2026-01-01T11:00:05Z,192.0.2.41,test,SUCCESS
2026-01-01T11:00:06Z,192.0.2.42,other,SUCCESS
"""


class PrivacyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        runtime = sync_playwright().start()
        cls.addClassCleanup(runtime.stop)
        cls.browser = runtime.chromium.launch(executable_path=shutil.which("chromium"))
        cls.addClassCleanup(cls.browser.close)

    @contextmanager
    def isolated_page(self, edition):
        url = "https://logguard.invalid/" + edition
        html = (ROOT / edition).read_bytes()
        requests, errors = [], []

        def intercept(route):
            req = route.request
            requests.append((req.method, req.url))
            if len(requests) == 1 and req.url == url and req.is_navigation_request():
                route.fulfill(body=html, content_type="text/html; charset=utf-8")
            else:
                route.abort()

        with self.browser.new_context(
            offline=True, service_workers="block", accept_downloads=True
        ) as context:
            context.route("**/*", intercept)
            page = context.new_page()
            page.set_default_timeout(5000)
            page.on("pageerror", lambda exc: errors.append(str(exc)))
            page.add_init_script("""
                window.policyEvents = [];
                document.addEventListener("securitypolicyviolation", event => {
                    window.policyEvents.push({
                        directive: event.effectiveDirective,
                        blocked: event.blockedURI,
                        disposition: event.disposition
                    });
                });
            """)
            page.goto(url)
            expect(page.locator("#chooseMode")).to_be_visible()
            self.assertEqual(page.locator("a[href],form,[src],iframe,link,object,embed").count(), 0)
            self.assertNotIn(b"unsafe-inline", html)
            self.assertNotIn(b"google.com", html)
            self.assertEqual(page.evaluate("window.policyEvents"), [])
            yield page
            self.assertEqual(errors, [])
            self.assertEqual(requests, [("GET", url)])

    def test_normal_use_stays_local(self):
        for edition in EDITIONS:
            with self.subTest(edition=edition), self.isolated_page(edition) as page:
                find = page.locator
                find("#pcMode").click()
                find("#open").click()
                find("#fileInput").set_input_files(
                    {"name": "sample.csv", "mimeType": "text/csv", "buffer": CSV}
                )
                expect(find("#total")).to_have_text("7")
                find("#ip").fill("192.0.2.41")
                find("#ip").press("Enter")
                expect(find("#total")).to_have_text("6")
                expect(find("#highCount")).to_have_text("1")
                with page.expect_download() as event:
                    find("#save").click()
                report = json.loads(event.value.path().read_bytes())
                self.assertEqual(report["eventos"], 6)
                self.assertEqual(report["fallos"], 5)
                self.assertEqual(len(report["alertas"]), 1)
                self.assertNotIn("192.0.2.42", json.dumps(report))
                find("#pcBack").click()

                find("#accountMode").click()
                for point in find("#points button").all():
                    point.click()
                    self.assertEqual(find("a[href],form").count(), 0)
                find("#points button").first.click()
                find("#responseBox .answer").nth(2).click()
                find("#summaryBtn").click()
                expect(find("#reportList")).to_be_visible()
                find("#toModes").click()

                find("#hardeningMode").click()
                find("#generatePlan").click()
                expect(find("#remediationPlan")).to_be_visible()
                find("#planList input").first.check()
                find("#toModes").click()
                expect(find("#chooseMode")).to_be_visible()
                self.assertEqual(page.evaluate("window.policyEvents"), [])

    def test_other_connections_blocked_by_policy(self):
        # The test page is offline. Only empty requests to reserved test names.
        for edition in EDITIONS:
            with self.subTest(edition=edition), self.isolated_page(edition) as page:
                page.evaluate("""
                  () => {
                    const target = 'https://privacy-test.invalid/';
                    const xhr = new XMLHttpRequest();
                    xhr.open('GET', target + 'xhr');
                    xhr.send();
                    navigator.sendBeacon(target + 'beacon', '');
                    const socket = new WebSocket('wss://privacy-test.invalid/socket');
                    const stream = new EventSource(target + 'events');
                    stream.onerror = () => stream.close();
                  }
                """)
                page.wait_for_function("window.policyEvents.length >= 4")
                events = page.evaluate("window.policyEvents")
                self.assertEqual(len(events), 4)
                for event in events:
                    self.assertEqual(event["directive"], "connect-src")
                    self.assertEqual(event["disposition"], "enforce")
                    self.assertEqual(event["blocked"].split("/")[2], "privacy-test.invalid")

    def test_csp_rejects_fetch_and_image_before_network(self):
        # Usar únicamente una URL reservada sin información del equipo.
        # El contexto permanece sin conexión y aborta solicitudes adicionales.
        probe = "https://privacy-test.invalid"
        for edition in EDITIONS:
            with self.subTest(edition=edition), self.isolated_page(edition) as page:
                outcomes = page.evaluate("""
                    async origin => {
                        const data = fetch(origin + "/data").then(() => true, () => false);
                        const image = new Promise(resolve => {
                            const img = new Image();
                            img.onload = () => resolve(true);
                            img.onerror = () => resolve(false);
                            img.src = origin + "/pixel.png";
                        });
                        return Promise.all([data, image]);
                    }
                """, probe)
                self.assertEqual(outcomes, [False, False])
                # Un error por falta de red no demuestra que la CSP esté activa.
                page.wait_for_function("window.policyEvents.length >= 2")
                events = page.evaluate("window.policyEvents")
                self.assertCountEqual(
                    [event["directive"] for event in events], ["connect-src", "img-src"]
                )
                for event in events:
                    self.assertEqual(event["disposition"], "enforce")
                    self.assertEqual(event["blocked"].split("/")[2], "privacy-test.invalid")


if __name__ == "__main__":
    unittest.main()
