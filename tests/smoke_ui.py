"""Comprehensive Playwright E2E UI verification for PetCare Hub (API 5201 + AppWeb 5202)."""
from __future__ import annotations

import os
import sys
import requests
from playwright.sync_api import sync_playwright, Page

API_BASE = os.environ.get("PETCARE_API_URL", "http://localhost:5201").rstrip("/")
WEB_BASE = os.environ.get("PETCARE_WEB_URL", "http://localhost:5202").rstrip("/")
SCREENSHOT_DIR = os.environ.get(
    "PETCARE_SCREENSHOT_DIR",
    r"C:\Users\ADMIN\.gemini\antigravity\brain\7176e49e-aae8-477e-8572-484e366bcb88",
)

PASSED = 0
FAILED = 0


def check(name: str, condition: bool, detail: str = "") -> None:
    global PASSED, FAILED
    if condition:
        PASSED += 1
        print(f"  [PASS] {name}")
    else:
        FAILED += 1
        print(f"  [FAIL] {name} -- {detail}")
        raise AssertionError(f"{name}: {detail}")


def verify_images_loaded(page: Page, label: str, require_jpg: bool = False) -> None:
    imgs = page.evaluate(
        """() => Array.from(document.querySelectorAll('img')).map(i => ({
            src: i.getAttribute('src') || '',
            complete: i.complete,
            naturalWidth: i.naturalWidth
        }))"""
    )
    broken = [i for i in imgs if not i["complete"] or i["naturalWidth"] <= 0]
    check(f"{label}: all images loaded ({len(imgs)} imgs)", len(broken) == 0, f"broken={broken}")
    if require_jpg:
        jpgs = [i for i in imgs if ".jpg" in i["src"].lower()]
        check(f"{label}: real .jpg photos rendered ({len(jpgs)} jpgs)", len(jpgs) >= 1, f"imgs={imgs}")


def attach_error_listeners(
    page: Page,
    console_errors: list[str],
    page_errors: list[str],
    http_errors: list[str],
    loaded_jpgs: set[str],
) -> None:
    page.on(
        "console",
        lambda msg: console_errors.append(f"{page.url}: {msg.text}")
        if msg.type == "error"
        else None,
    )
    page.on("pageerror", lambda err: page_errors.append(f"{page.url}: {err}"))

    def on_response(resp):
        status = resp.status
        url = resp.url
        if "/images/" in url and url.lower().endswith(".jpg") and status == 200:
            loaded_jpgs.add(url)
        if status >= 500:
            http_errors.append(f"{status} {url}")
        elif status == 404 and not url.endswith("/favicon.ico"):
            http_errors.append(f"{status} {url}")

    page.on("response", on_response)


def cleanup_booking_by_code(booking_code: str) -> None:
    if not booking_code:
        return
    r = requests.post(
        f"{API_BASE}/api/auth/login",
        json={"email": "admin@petcarehub.vn", "password": "Password123!"},
        timeout=10,
    )
    if r.status_code != 200:
        return
    token = r.json()["token"]
    headers = {"Authorization": f"Bearer {token}"}
    appts = requests.get(
        f"{API_BASE}/api/appointments",
        headers=headers,
        params={"search": booking_code, "pageSize": 20},
        timeout=10,
    )
    if appts.status_code == 200:
        for item in appts.json().get("items", []):
            if item.get("bookingCode") == booking_code:
                requests.delete(f"{API_BASE}/api/appointments/{item['id']}", headers=headers, timeout=10)


def launch_browser(p):
    try:
        return p.chromium.launch(channel="msedge", headless=True)
    except Exception:
        return p.chromium.launch(headless=True)


def main() -> int:
    os.makedirs(SCREENSHOT_DIR, exist_ok=True)
    console_errors: list[str] = []
    page_errors: list[str] = []
    http_errors: list[str] = []
    loaded_jpgs: set[str] = set()
    created_booking_code = ""

    try:
        with sync_playwright() as p:
            browser = launch_browser(p)

            # Desktop context (1440x900)
            ctx = browser.new_context(viewport={"width": 1440, "height": 900})
            page = ctx.new_page()
            attach_error_listeners(page, console_errors, page_errors, http_errors, loaded_jpgs)

            # 1. Home page desktop
            page.goto(f"{WEB_BASE}/", wait_until="networkidle")
            check("Home / title & hero", "PetCare Hub" in page.title(), f"title={page.title()}")
            verify_images_loaded(page, "Home desktop", require_jpg=True)
            overflow = page.evaluate("() => document.documentElement.scrollWidth > window.innerWidth")
            check("Home desktop no horizontal overflow", not overflow)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "home_desktop.png"), full_page=False)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "home_real_photos.png"), full_page=False)

            # 1b. Floating ChatBox AI widget (ML.NET)
            page.click("#pchChatToggle")
            page.wait_for_selector("#pchChatPanel.open", state="visible", timeout=5000)
            page.fill("#pchChatInput", "Chó bị ngứa da nên chọn dịch vụ nào?")
            page.click("#pchChatSend")
            page.wait_for_selector("#pchChatMessages .pch-chat-meta-row", state="visible", timeout=10000)
            check(
                "ChatBox AI reply + intent badge + suggested services",
                page.locator("#pchChatMessages .pch-chat-reply-text").count() >= 1
                and page.locator("#pchChatMessages .pch-chat-meta-row .pch-badge").count() >= 1
                and page.locator("#pchChatMessages .pch-chat-service-card").count() >= 1,
            )
            verify_images_loaded(page, "Home ChatBox AI open")
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "chatbox_ai.png"), full_page=False)
            page.click("#pchChatClose")

            # 2. Services catalog + filtering/search + Details
            page.goto(f"{WEB_BASE}/Services", wait_until="networkidle")
            verify_images_loaded(page, "Services catalog", require_jpg=True)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "services_real_photos.png"), full_page=False)
            page.fill('input[name="search"]', "Tắm")
            page.select_option('select[name="petType"]', "Dog")
            page.click('form[action="/Services"] button[type="submit"]')
            page.wait_for_load_state("networkidle")
            check(
                "Services search/filter returns results",
                page.locator('a[href^="/Services/Details/"]').count() >= 1,
            )

            page.goto(f"{WEB_BASE}/Services/Details/1", wait_until="networkidle")
            verify_images_loaded(page, "Service Details 1", require_jpg=True)
            check("Service Details 1 loaded", page.locator("h1").count() >= 1)

            # 3. Customer demo login -> Pets -> Pet Details -> Create Booking 3-step wizard -> My Bookings
            page.goto(f"{WEB_BASE}/Account/Login", wait_until="networkidle")
            page.locator('form[action="/Account/DemoLogin"]:has(input[value="khachhang@petcarehub.vn"]) button').click()
            page.wait_for_load_state("networkidle")
            check("Customer demo login succeeded", "Đăng xuất" in page.content())

            page.goto(f"{WEB_BASE}/Pets", wait_until="networkidle")
            verify_images_loaded(page, "My Pets", require_jpg=True)
            check("My Pets lists pets", page.locator('a[href^="/Pets/Details/"]').count() >= 1)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "pets_real_photos.png"), full_page=False)

            page.goto(f"{WEB_BASE}/Pets/Details/1", wait_until="networkidle")
            verify_images_loaded(page, "Pet Details 1")
            check("Pet Details 1 health timeline visible", page.locator(".pch-timeline").count() >= 1)
            check(
                "Pet Details 1 AI recommendations visible",
                page.locator("#petAiRecommendSection").count() == 1
                and page.locator('#petAiRecommendSection a[href^="/Bookings/Create?serviceId="]').count() >= 1,
            )
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "pet_details.png"), full_page=False)

            # Booking wizard 3 steps + ML.NET Smart Recommender
            page.goto(f"{WEB_BASE}/Bookings/Create", wait_until="networkidle")
            verify_images_loaded(page, "Booking Wizard")
            page.fill("#aiSymptomInput", "Bé bị ngứa da, rụng lông")
            page.click("#btnAiRecommend")
            page.wait_for_selector("#aiRecommendResult [data-ai-pick]", state="visible", timeout=10000)
            check(
                "Booking Wizard ML.NET AI recommender renders",
                page.locator("#aiRecommendResult [data-ai-pick]").count() >= 1,
            )
            # Step 1 -> Step 2
            page.click('#wizardStep1 button:has-text("Tiếp tục")')
            page.wait_for_selector("#wizardStep2", state="visible")
            # Check first service checkbox
            first_svc = page.locator(".svc-checkbox").first
            if not first_svc.is_checked():
                first_svc.check()
            # Step 2 -> Step 3
            page.click('#wizardStep2 button:has-text("Tiếp tục")')
            page.wait_for_selector("#wizardStep3", state="visible")
            page.fill("#appointmentDate", "2026-12-30")
            page.dispatch_event("#appointmentDate", "change")
            page.wait_for_selector("#slotsContainer .pch-slot-btn:not([disabled])", timeout=10000)
            page.locator("#slotsContainer .pch-slot-btn:not([disabled])").first.click()
            page.fill("#customerNotes", "QA Playwright UI smoke booking")
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "booking_wizard.png"), full_page=False)

            page.click("#confirmBookingBtn")
            page.wait_for_selector("#wizardSuccess", state="visible", timeout=10000)
            created_booking_code = page.locator("#createdBookingCode").inner_text().strip()
            check("Booking wizard created booking code", created_booking_code.startswith("PC-"), f"code={created_booking_code}")

            page.goto(f"{WEB_BASE}/Bookings", wait_until="networkidle")
            check("My Bookings displays newly created booking", created_booking_code in page.content(), f"code={created_booking_code}")

            # Clean up UI test booking before Admin Dashboard verification/screenshot
            cleanup_booking_by_code(created_booking_code)
            created_booking_code = ""

            # 4. Logout -> Admin demo login -> Admin pages
            page.locator('form[action="/Account/Logout"] button').click()
            page.wait_for_load_state("networkidle")

            page.goto(f"{WEB_BASE}/Account/Login", wait_until="networkidle")
            page.locator('form[action="/Account/DemoLogin"]:has(input[value="admin@petcarehub.vn"]) button').click()
            page.wait_for_load_state("networkidle")

            page.goto(f"{WEB_BASE}/Admin/Dashboard", wait_until="networkidle")
            verify_images_loaded(page, "Admin /Admin/Dashboard")
            check("Admin Dashboard loaded with SVG chart", page.locator("svg rect").count() >= 1)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "admin_dashboard.png"), full_page=False)

            for admin_path in [
                "/Admin/Appointments",
                "/Admin/Services",
                "/Admin/HealthRecords",
                "/Admin/Users",
            ]:
                page.goto(f"{WEB_BASE}{admin_path}", wait_until="networkidle")
                verify_images_loaded(page, f"Admin {admin_path}")
                check(f"Admin {admin_path} loaded", page.locator("h1").count() >= 1)

            # Admin AI Insights (ML.NET)
            page.goto(f"{WEB_BASE}/Admin/AiInsights", wait_until="networkidle")
            ai_html = page.content()
            check(
                "Admin AiInsights loaded with 3 models & review sentiment",
                page.locator("h1").count() >= 1
                and all(
                    zf in ai_html
                    for zf in [
                        "chat_intent_model.zip",
                        "service_recommender_model.zip",
                        "review_sentiment_model.zip",
                    ]
                )
                and page.locator(".pch-progress-fill").count() >= 3
                and page.locator(".pch-table tbody tr").count() >= 1,
                f"zip_count={page.locator('code:has-text(\".zip\")').count()} rows={page.locator('.pch-table tbody tr').count()}",
            )
            page.click("#btnPgSentiment")
            page.wait_for_selector("#pgSentimentResult .pch-badge", state="visible", timeout=10000)
            page.click("#btnPgRecommend")
            page.wait_for_selector("#pgRecommendResult .pch-badge", state="visible", timeout=10000)
            check(
                "Admin AiInsights live ML.NET playgrounds work",
                page.locator("#pgSentimentResult .pch-badge").count() >= 1
                and page.locator("#pgRecommendResult .pch-badge").count() >= 1,
            )
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "admin_ai_insights.png"), full_page=False)

            # 5. Swagger UI
            page.goto(f"{API_BASE}/swagger/index.html", wait_until="networkidle")
            page.wait_for_selector(".swagger-ui .opblock-tag", timeout=10000)
            check("Swagger UI rendered operations", page.locator(".swagger-ui .opblock-tag").count() >= 5)
            page.screenshot(path=os.path.join(SCREENSHOT_DIR, "swagger_ui.png"), full_page=False)

            ctx.close()

            # 6. Mobile context (390x844)
            mctx = browser.new_context(viewport={"width": 390, "height": 844})
            mpage = mctx.new_page()
            attach_error_listeners(mpage, console_errors, page_errors, http_errors, loaded_jpgs)
            mpage.goto(f"{WEB_BASE}/", wait_until="networkidle")
            verify_images_loaded(mpage, "Home mobile")
            m_overflow = mpage.evaluate("() => document.documentElement.scrollWidth > window.innerWidth")
            check("Home mobile no horizontal overflow", not m_overflow)
            mpage.screenshot(path=os.path.join(SCREENSHOT_DIR, "home_mobile.png"), full_page=False)
            mctx.close()

            browser.close()

        check("Zero console errors", len(console_errors) == 0, f"errors={console_errors}")
        check("Zero uncaught page errors", len(page_errors) == 0, f"errors={page_errors}")
        check("Zero HTTP 5xx / unexpected 404s", len(http_errors) == 0, f"errors={http_errors}")
        check(
            f"Real /images/*.jpg loaded with HTTP 200 ({len(loaded_jpgs)} unique)",
            len(loaded_jpgs) >= 12,
            f"loaded={sorted(loaded_jpgs)}",
        )

    finally:
        cleanup_booking_by_code(created_booking_code)

    print(f"\nUI E2E SUMMARY: {PASSED} passed, {FAILED} failed")
    return 0 if FAILED == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
