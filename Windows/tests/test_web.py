"""Prueba local de los tres modos sin servidor ni acceso a la red.

Desde la carpeta del proyecto de Windows:
    python -m pip install playwright
    python -m playwright install chromium
    python web/build.py
    python tests/test_web.py
"""
import json
from pathlib import Path
import re
import shutil
import unittest

from playwright.sync_api import expect, sync_playwright


PROJECT = Path(__file__).resolve().parents[1]


class LogGuardWeb(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.html = (PROJECT.parent / "LogGuard-Modos.html").read_text(encoding="utf-8")
        cls.example = json.loads(
            (PROJECT / "web" / "auditoria-ejemplo.json").read_text(encoding="utf-8")
        )
        runtime = sync_playwright().start()
        cls.addClassCleanup(runtime.stop)
        cls.browser = runtime.chromium.launch(executable_path=shutil.which("chromium"))
        cls.addClassCleanup(cls.browser.close)

    def test_workshop_examples(self):
        # Reproduce the three comparisons in docs/workshop without real inputs.
        cases = [
            ("192.0.2.15", 6, 1, 0),
            ("198.51.100.8", 7, 0, 1),
            ("203.0.113.77", 0, 0, 0),
        ]
        for edition in ("LogGuard-EN.html", "LogGuard-Modos.html"):
            with self.subTest(edition=edition), self.browser.new_context(offline=True) as context:
                page = context.new_page()
                page.set_default_timeout(5000)
                page.set_content((PROJECT.parent / edition).read_text(encoding="utf-8"))
                find = page.locator
                find("#pcMode").click()
                find("#demo").click()
                for source, total, high, medium in cases:
                    find("#ip").fill(source)
                    expect(find("#total")).to_have_text(str(total))
                    expect(find("#highCount")).to_have_text(str(high))
                    expect(find("#midCount")).to_have_text(str(medium))
                    if not total:
                        expect(find("#view")).to_be_disabled()
                        expect(find("#save")).to_be_disabled()
                        continue
                    find("#view").click()
                    expect(find("#rows tr")).to_have_count(total)
                    if high:
                        expect(find("#rows tr").nth(4)).to_contain_text("10:03:45")
                        expect(find("#rows tr").nth(5)).to_contain_text("10:04:10")
                    else:
                        expect(find("#rows tr").filter(has_text="omar")).to_have_count(2)
                    page.keyboard.press("Escape")

    def test_ordenador_y_movil(self):
        for width, height in [(1280, 900), (390, 844)]:
            with self.subTest(width=width):
                with self.browser.new_context(
                    viewport={"width": width, "height": height},
                    offline=True,
                    accept_downloads=True,
                ) as context:
                    requests, errors = [], []
                    context.on("request", lambda request: requests.append(request.url))
                    page = context.new_page()
                    page.on("pageerror", lambda error: errors.append(str(error)))
                    page.set_default_timeout(5000)
                    page.set_content(self.html)
                    self.check_audit(page)
                    self.check_previous_modes(page)
                    self.assertEqual(errors, [])
                    self.assertEqual(
                        [url for url in requests if not url.startswith(("blob:", "data:"))],
                        [],
                    )

    def check_width(self, page):
        self.assertTrue(page.evaluate("document.documentElement.scrollWidth <= innerWidth"))

    def check_audit(self, page):
        find = page.locator
        expect(find("#chooseMode")).to_be_visible()
        expect(find(".modes article")).to_have_count(3)
        self.check_width(page)
        find("#hardeningMode").click()
        expect(find("#hardening")).to_be_visible()
        expect(find("#hardening")).to_contain_text(
            re.compile("simulaci[oó]n", re.IGNORECASE), use_inner_text=True
        )
        expect(find("#pc")).to_be_hidden()
        expect(find("#auditMode")).to_be_hidden()
        expect(find("#remediationPlan")).to_be_hidden()

        self.assertEqual(self.example["version"], 1)
        self.assertEqual(self.example["modo"], "auditoria_local")
        self.assertEqual(self.example["origen"], "simulacion")
        findings = self.example["hallazgos"]
        self.assertEqual(len({item["categoria"] for item in findings}), 4)
        self.assertEqual(len({item["nivel"] for item in findings}), 3)
        self.assertEqual(len({item["id"] for item in findings}), len(findings))
        rows = find("#findingList [data-id]")
        expect(rows).to_have_count(len(findings))
        by_id = {row.get_attribute("data-id"): row for row in rows.all()}
        for item in findings:
            row = by_id[str(item["id"])]
            expect(row).to_be_visible()
            expect(row).to_contain_text(item["titulo"])
            expect(row).to_contain_text(item["detalle"])
        self.check_width(page)

        with page.expect_download() as download:
            find("#downloadAudit").click()
        self.assertEqual(json.loads(download.value.path().read_bytes()), self.example)

        find("#generatePlan").click()
        plan = find("#remediationPlan")
        expect(plan).to_be_visible()
        for item in findings:
            self.assertTrue(item["recomendaciones"])
            for step in item["recomendaciones"]:
                expect(plan).to_contain_text(step)
        self.check_width(page)
        find("#toModes").click()
        expect(find("#chooseMode")).to_be_visible()
        expect(find("#hardening")).to_be_hidden()
        find("#hardeningMode").click()
        expect(plan).to_be_hidden()
        expect(find("#generatePlan")).to_be_visible()
        find("#toModes").click()

    def check_previous_modes(self, page):
        find = page.locator
        find("#accountMode").click()
        expect(find("#auditStatus")).to_have_text("Sin revisar")
        find("#responseBox .answer").nth(2).click()
        expect(find("#auditStatus")).to_have_text("Alerta crítica")
        find("#toModes").click()
        find("#pcMode").click()
        find("#demo").click()
        for key, count in [("total", "19"), ("highCount", "1"), ("midCount", "1")]:
            expect(find("#" + key)).to_have_text(count)
        find("#pcBack").click()
        find("#accountMode").click()
        expect(find("#auditStatus")).to_have_text("Sin revisar")
        find("#toModes").click()
        expect(find("#chooseMode")).to_be_visible()



class EnglishAudit(unittest.TestCase):
    def test_filters_exports_and_isolation(self):
        with sync_playwright() as runtime:
            browser = runtime.chromium.launch(executable_path=shutil.which("chromium"))
            with browser.new_context(offline=True, accept_downloads=True) as context:
                page = context.new_page()
                errors, requests = [], []
                page.on("pageerror", lambda error: errors.append(str(error)))
                context.on("request", lambda request: requests.append(request.url))
                page.set_default_timeout(3500)
                html = (PROJECT.parent / "LogGuard-EN.html").read_text(encoding="utf-8")
                sample = json.loads((PROJECT / "web" / "audit-example.json").read_text(encoding="utf-8"))
                self.assertEqual(sample["source"], "simulation")
                self.assertEqual(sample["mode"], "local_audit")
                rows = sample["findings"]
                total = sum(len(row["recommendations"]) for row in rows)
                self.assertEqual(len({r["category"] for r in rows}), 4)
                self.assertEqual({r["severity"] for r in rows}, {"safe", "critical", "review"})
                page.set_content(html)
                loc = page.locator
                for width in (1280, 390):
                    page.set_viewport_size({"width":width, "height":850})
                    page.get_by_role("button", name="Start audit").click()
                    expect(loc("#hardening .simulated")).to_contain_text("Simulation")
                    visible = loc("#findingList .finding:visible")
                    expect(visible).to_have_count(len(rows))
                    for row in rows:
                        expect(visible.filter(has_text=row["title"])).to_contain_text(row["detail"])
                    loc('[data-level="critical"]').click()
                    expect(visible).to_have_count(sum(r["severity"]=="critical" for r in rows))
                    loc("#categoryFilter").select_option("ports")
                    expect(loc("#noResults")).to_be_visible()
                    loc("#resetFindings").click()
                    loc("#categoryFilter").select_option("persistence")
                    loc("#generatePlan").click()
                    plan = loc("#planList")
                    expect(plan.locator("article").first).to_contain_text("Critical alert")
                    expect(plan.locator("input")).to_have_count(total)
                    expect(plan.locator("input:checked")).to_have_count(0)
                    plan.locator("input").first.check()
                    for row in rows:
                        for step in row["recommendations"]:
                            expect(plan).to_contain_text(step)
                    with page.expect_download() as event:
                        loc("#savePlan").click()
                    text = event.value.path().read_text(encoding="utf-8")
                    self.assertIn("SIMULATION", text)
                    self.assertEqual(text.count("[x]"), 1)
                    self.assertTrue(page.evaluate("document.documentElement.scrollWidth <= innerWidth"))
                    loc("#backToFindings").click()
                    with page.expect_download() as event:
                        loc("#downloadAudit").click()
                    self.assertEqual(json.loads(event.value.path().read_bytes()), sample)
                    loc("#toModes").click()
                    expect(loc("#planList input")).to_have_count(0)
                    loc("#accountMode").click()
                    expect(loc("#auditStatus")).to_have_text("Not reviewed")
                    loc("#toModes").click()
                    loc("#pcMode").click()
                    loc("#demo").click()
                    expect(loc("#total")).to_have_text("19")
                    loc("#pcBack").click()
                self.assertFalse(errors)
                self.assertFalse([u for u in requests if not u.startswith("blob:")])
            browser.close()


if __name__ == "__main__":
    unittest.main()
