"""Comprehensive API smoke & integration tests for PetCare Hub (port 5201)."""
from __future__ import annotations

import os
import sys
import time
import uuid
import requests

API_BASE = os.environ.get("PETCARE_API_URL", "http://localhost:5201").rstrip("/")
PASSWORD = "Password123!"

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


def auth_headers(token: str) -> dict[str, str]:
    return {"Authorization": f"Bearer {token}"}


def login(email: str, password: str = PASSWORD) -> tuple[str, dict]:
    r = requests.post(
        f"{API_BASE}/api/auth/login",
        json={"email": email, "password": password},
        timeout=10,
    )
    check(f"Login {email}", r.status_code == 200, f"status={r.status_code} body={r.text}")
    data = r.json()
    return data["token"], data["user"]


def main() -> int:
    cleanup_actions: list[tuple[str, callable]] = []

    try:
        print(f"=== PetCare Hub API Smoke Tests ({API_BASE}) ===")

        # 1. Health & Swagger
        r = requests.get(f"{API_BASE}/api/health", timeout=10)
        check("GET /api/health -> 200", r.status_code == 200, f"status={r.status_code}")
        hj = r.json()
        check(
            "GET /api/health Connected",
            hj.get("status") == "Healthy" and hj.get("database") == "Connected",
            f"body={hj}",
        )

        r = requests.get(f"{API_BASE}/swagger/v1/swagger.json", timeout=10)
        check("GET /swagger/v1/swagger.json -> 200", r.status_code == 200, f"status={r.status_code}")
        sj = r.json()
        check(
            "Swagger OpenAPI JSON valid",
            "openapi" in sj and "paths" in sj and "/api/health" in sj["paths"],
            f"keys={list(sj.keys())}",
        )

        # Login seeded accounts
        admin_token, admin_user = login("admin@petcarehub.vn")
        staff_token, staff_user = login("bs.minh@petcarehub.vn")
        cust_a_token, cust_a_user = login("khachhang@petcarehub.vn")
        cust_b_token, cust_b_user = login("hoa.nguyen@petcarehub.vn")

        # 2. Auth: register, duplicate 409, login, wrong password 401, /me, /profile
        unique_email = f"qa.smoke.{int(time.time())}.{uuid.uuid4().hex[:6]}@example.com"
        reg_payload = {
            "fullName": "QA Smoke User",
            "email": unique_email,
            "phone": "0909888777",
            "password": PASSWORD,
        }
        r = requests.post(f"{API_BASE}/api/auth/register", json=reg_payload, timeout=10)
        check("POST /api/auth/register -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        reg_data = r.json()
        temp_token = reg_data["token"]
        temp_user_id = reg_data["user"]["id"]
        cleanup_actions.append((
            f"Deactivate temp user {temp_user_id}",
            lambda uid=temp_user_id: requests.patch(
                f"{API_BASE}/api/users/{uid}/role",
                headers=auth_headers(admin_token),
                json={"role": "Customer", "isActive": False},
                timeout=10,
            ),
        ))

        r = requests.post(f"{API_BASE}/api/auth/register", json=reg_payload, timeout=10)
        check("Duplicate register -> 409", r.status_code == 409, f"status={r.status_code}")

        r = requests.post(
            f"{API_BASE}/api/auth/login",
            json={"email": unique_email, "password": "WrongPassword!"},
            timeout=10,
        )
        check("Wrong password -> 401", r.status_code == 401, f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/auth/me", timeout=10)
        check("GET /api/auth/me without token -> 401", r.status_code == 401, f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/auth/me", headers=auth_headers(temp_token), timeout=10)
        check(
            "GET /api/auth/me with token -> 200",
            r.status_code == 200 and r.json().get("email") == unique_email,
            f"status={r.status_code} {r.text}",
        )

        r = requests.put(
            f"{API_BASE}/api/auth/profile",
            headers=auth_headers(temp_token),
            json={"fullName": "QA Smoke Updated", "phone": "0909777666", "avatarUrl": "/images/pet-cat.jpg"},
            timeout=10,
        )
        check(
            "PUT /api/auth/profile -> 200",
            r.status_code == 200 and r.json().get("fullName") == "QA Smoke Updated",
            f"status={r.status_code} {r.text}",
        )

        # 3. Role auth: Customer calling Admin endpoints -> 403
        r = requests.get(f"{API_BASE}/api/users", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer GET /api/users -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/dashboard/summary", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer GET /api/dashboard/summary -> 403", r.status_code == 403, f"status={r.status_code}")

        # 4. Categories CRUD
        r = requests.get(f"{API_BASE}/api/categories", timeout=10)
        check("GET /api/categories -> 200 (>=5)", r.status_code == 200 and len(r.json()) >= 5, f"status={r.status_code}")
        cat1_id = r.json()[0]["id"]

        cat_slug = f"qa-cat-{uuid.uuid4().hex[:6]}"
        r = requests.post(
            f"{API_BASE}/api/categories",
            headers=auth_headers(cust_a_token),
            json={"name": "QA Cat", "slug": cat_slug, "displayOrder": 99, "isActive": True},
            timeout=10,
        )
        check("Customer POST /api/categories -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.post(
            f"{API_BASE}/api/categories",
            headers=auth_headers(admin_token),
            json={"name": "QA Cat", "slug": cat_slug, "description": "Temp", "iconName": "sparkles", "displayOrder": 99, "isActive": True},
            timeout=10,
        )
        check("Admin POST /api/categories -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        new_cat_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete category {new_cat_id}",
            lambda cid=new_cat_id: requests.delete(f"{API_BASE}/api/categories/{cid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.put(
            f"{API_BASE}/api/categories/{new_cat_id}",
            headers=auth_headers(admin_token),
            json={"name": "QA Cat Updated", "slug": cat_slug, "description": "Temp2", "iconName": "sparkles", "displayOrder": 98, "isActive": True},
            timeout=10,
        )
        check("Admin PUT /api/categories/{id} -> 200", r.status_code == 200 and r.json()["name"] == "QA Cat Updated", f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/categories/{cat1_id}", headers=auth_headers(admin_token), timeout=10)
        check("DELETE category with services -> 409", r.status_code == 409, f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/categories/{new_cat_id}", headers=auth_headers(admin_token), timeout=10)
        check("Admin DELETE empty category -> 204", r.status_code == 204, f"status={r.status_code}")

        # 5. Services CRUD + filters + GET/{id}
        r = requests.get(
            f"{API_BASE}/api/services",
            params={"categoryId": 1, "petType": "Dog", "search": "Tắm", "sort": "price_asc", "page": 1, "pageSize": 5},
            timeout=10,
        )
        check("GET /api/services with filters -> 200", r.status_code == 200 and len(r.json().get("items", [])) >= 1, f"status={r.status_code} {r.text}")

        r = requests.get(f"{API_BASE}/api/services/1", timeout=10)
        check(
            "GET /api/services/1 -> 200 with reviews/rating",
            r.status_code == 200 and "averageRating" in r.json() and "recentReviews" in r.json(),
            f"status={r.status_code}",
        )

        r = requests.post(
            f"{API_BASE}/api/services",
            headers=auth_headers(admin_token),
            json={
                "categoryId": 1,
                "name": "QA Temp Grooming",
                "description": "Temp test service",
                "price": 199000,
                "durationMinutes": 30,
                "petTypeTarget": "All",
                "imageUrl": "/images/service-grooming.jpg",
                "isFeatured": False,
                "isActive": True,
            },
            timeout=10,
        )
        check("Admin POST /api/services -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        new_svc_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete service {new_svc_id}",
            lambda sid=new_svc_id: requests.delete(f"{API_BASE}/api/services/{sid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.put(
            f"{API_BASE}/api/services/{new_svc_id}",
            headers=auth_headers(admin_token),
            json={
                "categoryId": 1,
                "name": "QA Temp Grooming v2",
                "description": "Updated",
                "price": 220000,
                "durationMinutes": 40,
                "petTypeTarget": "Dog",
                "imageUrl": "/images/service-grooming.jpg",
                "isFeatured": False,
                "isActive": True,
            },
            timeout=10,
        )
        check("Admin PUT /api/services/{id} -> 200", r.status_code == 200 and r.json()["price"] == 220000, f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/services/{new_svc_id}", headers=auth_headers(admin_token), timeout=10)
        check("Admin DELETE /api/services/{id} -> 204", r.status_code == 204, f"status={r.status_code}")

        # 6. Pets CRUD + ownership check
        r = requests.post(
            f"{API_BASE}/api/pets",
            headers=auth_headers(cust_a_token),
            json={"name": "QA Puppy", "species": "Chó", "breed": "Corgi", "gender": "Đực", "weightKg": 8.5},
            timeout=10,
        )
        check("Customer A POST /api/pets -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        pet_a_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete pet {pet_a_id}",
            lambda pid=pet_a_id: requests.delete(f"{API_BASE}/api/pets/{pid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.get(f"{API_BASE}/api/pets", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer A GET /api/pets -> 200", r.status_code == 200 and any(p["id"] == pet_a_id for p in r.json()), f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/pets/{pet_a_id}", headers=auth_headers(cust_b_token), timeout=10)
        check("Customer B GET Customer A pet -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.put(
            f"{API_BASE}/api/pets/{pet_a_id}",
            headers=auth_headers(cust_b_token),
            json={"name": "Hack", "species": "Chó"},
            timeout=10,
        )
        check("Customer B PUT Customer A pet -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.put(
            f"{API_BASE}/api/pets/{pet_a_id}",
            headers=auth_headers(cust_a_token),
            json={"name": "QA Puppy Updated", "species": "Chó", "breed": "Corgi", "gender": "Đực", "weightKg": 9.0, "isActive": True},
            timeout=10,
        )
        check("Customer A PUT /api/pets/{id} -> 200", r.status_code == 200 and r.json()["name"] == "QA Puppy Updated", f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/pets/{pet_a_id}", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer A DELETE /api/pets/{id} -> 204", r.status_code == 204, f"status={r.status_code}")

        # 7. Appointments: available-slots, POST, double-booking 409, PUT reschedule, PATCH workflow, Customer cancel, DELETE
        test_date = "2026-12-29"
        r = requests.get(f"{API_BASE}/api/appointments/available-slots", params={"date": test_date}, timeout=10)
        check("GET /api/appointments/available-slots -> 200 (7 slots)", r.status_code == 200 and len(r.json()) == 7, f"status={r.status_code}")

        # Get Customer A's first seeded pet
        r = requests.get(f"{API_BASE}/api/pets", headers=auth_headers(cust_a_token), timeout=10)
        cust_a_pet_id = r.json()[0]["id"]

        r = requests.post(
            f"{API_BASE}/api/appointments",
            headers=auth_headers(cust_a_token),
            json={
                "petId": cust_a_pet_id,
                "staffId": staff_user["id"],
                "appointmentDate": test_date,
                "timeSlot": "09:30",
                "serviceIds": [1],
                "customerNotes": "QA smoke test booking",
            },
            timeout=10,
        )
        check("POST /api/appointments -> 201", r.status_code == 201 and r.json()["status"] == "Pending", f"status={r.status_code} {r.text}")
        appt1_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete appointment {appt1_id}",
            lambda aid=appt1_id: requests.delete(f"{API_BASE}/api/appointments/{aid}", headers=auth_headers(admin_token), timeout=10),
        ))

        # Double-booking conflict (same pet & same staff & slot)
        r = requests.post(
            f"{API_BASE}/api/appointments",
            headers=auth_headers(cust_a_token),
            json={
                "petId": cust_a_pet_id,
                "staffId": staff_user["id"],
                "appointmentDate": test_date,
                "timeSlot": "09:30",
                "serviceIds": [1],
            },
            timeout=10,
        )
        check("Double-booking appointment -> 409", r.status_code == 409, f"status={r.status_code}")

        # Reschedule PUT to 10:30
        r = requests.put(
            f"{API_BASE}/api/appointments/{appt1_id}",
            headers=auth_headers(cust_a_token),
            json={
                "staffId": staff_user["id"],
                "appointmentDate": test_date,
                "timeSlot": "10:30",
                "serviceIds": [1],
                "customerNotes": "Rescheduled to 10:30",
            },
            timeout=10,
        )
        check("PUT /api/appointments/{id} reschedule -> 200", r.status_code == 200 and r.json()["timeSlot"] == "10:30", f"status={r.status_code}")

        # Customer cancel rule (create 2nd appointment, verify cannot Confirm as Customer -> 403, can Cancel -> 200, then DELETE)
        r = requests.post(
            f"{API_BASE}/api/appointments",
            headers=auth_headers(cust_a_token),
            json={
                "petId": cust_a_pet_id,
                "staffId": staff_user["id"],
                "appointmentDate": test_date,
                "timeSlot": "13:30",
                "serviceIds": [1],
                "customerNotes": "QA cancel test",
            },
            timeout=10,
        )
        check("POST 2nd appointment for cancel test -> 201", r.status_code == 201, f"status={r.status_code}")
        appt2_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete appointment {appt2_id}",
            lambda aid=appt2_id: requests.delete(f"{API_BASE}/api/appointments/{aid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.patch(
            f"{API_BASE}/api/appointments/{appt2_id}/status",
            headers=auth_headers(cust_a_token),
            json={"status": "Confirmed"},
            timeout=10,
        )
        check("Customer PATCH Confirmed -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.patch(
            f"{API_BASE}/api/appointments/{appt2_id}/status",
            headers=auth_headers(cust_a_token),
            json={"status": "Cancelled"},
            timeout=10,
        )
        check("Customer PATCH Cancelled -> 200", r.status_code == 200 and r.json()["status"] == "Cancelled", f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/appointments/{appt2_id}", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer DELETE Cancelled appointment -> 204", r.status_code == 204, f"status={r.status_code}")

        # Workflow Pending -> Confirmed -> InProgress -> Completed
        for next_status in ["Confirmed", "InProgress", "Completed"]:
            r = requests.patch(
                f"{API_BASE}/api/appointments/{appt1_id}/status",
                headers=auth_headers(staff_token),
                json={"status": next_status, "staffNotes": f"QA step {next_status}"},
                timeout=10,
            )
            check(f"Staff PATCH status -> {next_status}", r.status_code == 200 and r.json()["status"] == next_status, f"status={r.status_code} {r.text}")

        # 8. HealthRecords CRUD + upcomingOnly=true
        r = requests.post(
            f"{API_BASE}/api/health-records",
            headers=auth_headers(staff_token),
            json={
                "petId": cust_a_pet_id,
                "recordType": "Vaccination",
                "title": "QA Temp Vaccine",
                "diagnosis": "Healthy",
                "treatment": "Rabies booster",
                "weightKg": 12.0,
                "nextDueDate": "2027-02-15",
            },
            timeout=10,
        )
        check("Staff POST /api/health-records -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        hr_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete health record {hr_id}",
            lambda hid=hr_id: requests.delete(f"{API_BASE}/api/health-records/{hid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.get(
            f"{API_BASE}/api/health-records",
            headers=auth_headers(cust_a_token),
            params={"upcomingOnly": "true"},
            timeout=10,
        )
        check(
            "GET /api/health-records?upcomingOnly=true -> 200",
            r.status_code == 200 and any(x["id"] == hr_id for x in r.json()),
            f"status={r.status_code}",
        )

        r = requests.put(
            f"{API_BASE}/api/health-records/{hr_id}",
            headers=auth_headers(staff_token),
            json={
                "recordType": "Vaccination",
                "title": "QA Temp Vaccine Updated",
                "diagnosis": "Good",
                "treatment": "Rabies booster v2",
                "weightKg": 12.2,
                "nextDueDate": "2027-02-20",
            },
            timeout=10,
        )
        check("Staff PUT /api/health-records/{id} -> 200", r.status_code == 200 and r.json()["title"] == "QA Temp Vaccine Updated", f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/health-records/{hr_id}", headers=auth_headers(staff_token), timeout=10)
        check("Staff DELETE /api/health-records/{id} -> 204", r.status_code == 204, f"status={r.status_code}")

        # 9. Reviews: POST on completed appointment, duplicate 409, DELETE cleanup
        r = requests.post(
            f"{API_BASE}/api/reviews",
            headers=auth_headers(cust_a_token),
            json={"appointmentId": appt1_id, "serviceId": 1, "rating": 5, "comment": "QA smoke review"},
            timeout=10,
        )
        check("Customer POST /api/reviews -> 201", r.status_code == 201, f"status={r.status_code} {r.text}")
        rev_id = r.json()["id"]
        cleanup_actions.append((
            f"Delete review {rev_id}",
            lambda rid=rev_id: requests.delete(f"{API_BASE}/api/reviews/{rid}", headers=auth_headers(admin_token), timeout=10),
        ))

        r = requests.post(
            f"{API_BASE}/api/reviews",
            headers=auth_headers(cust_a_token),
            json={"appointmentId": appt1_id, "serviceId": 1, "rating": 4, "comment": "Duplicate"},
            timeout=10,
        )
        check("Duplicate review -> 409", r.status_code == 409, f"status={r.status_code}")

        r = requests.delete(f"{API_BASE}/api/reviews/{rev_id}", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer DELETE /api/reviews/{id} -> 204", r.status_code == 204, f"status={r.status_code}")

        # Delete completed test appointment as Admin so seeded data remains pristine
        r = requests.delete(f"{API_BASE}/api/appointments/{appt1_id}", headers=auth_headers(admin_token), timeout=10)
        check("Admin DELETE completed test appointment -> 204", r.status_code == 204, f"status={r.status_code}")

        # 10. Users
        r = requests.get(f"{API_BASE}/api/users/staff", timeout=10)
        check("GET /api/users/staff -> 200 (>=3)", r.status_code == 200 and len(r.json()) >= 3, f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/users", headers=auth_headers(admin_token), timeout=10)
        check("Admin GET /api/users -> 200 (>=6)", r.status_code == 200 and len(r.json()) >= 6, f"status={r.status_code}")

        # Deactivate temp registered user before dashboard summary check
        r = requests.patch(
            f"{API_BASE}/api/users/{temp_user_id}/role",
            headers=auth_headers(admin_token),
            json={"role": "Customer", "isActive": False},
            timeout=10,
        )
        check("Admin deactivate temp user -> 200", r.status_code == 200, f"status={r.status_code}")

        # 11. Dashboard summary (Admin & Staff)
        for role_name, tok in [("Admin", admin_token), ("Staff", staff_token)]:
            r = requests.get(f"{API_BASE}/api/dashboard/summary", headers=auth_headers(tok), timeout=10)
            check(f"{role_name} GET /api/dashboard/summary -> 200", r.status_code == 200, f"status={r.status_code}")
            dj = r.json()
            check(
                f"{role_name} dashboard pristine totals",
                dj["totalPets"] == 6 and dj["totalCustomers"] == 2 and len(dj["statusBreakdown"]) == 5,
                f"summary={dj}",
            )

        # 12. Machine Learning (ML.NET - C#) endpoints & .zip artifacts
        r = requests.post(
            f"{API_BASE}/api/ml/chat",
            json={"message": "Chó bị ngứa da nên chọn dịch vụ nào?", "petSpecies": "Chó"},
            timeout=10,
        )
        check("POST /api/ml/chat (vet_health) -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        chat_vet = r.json()
        check(
            "ML chat vet_health intent & suggestedServices",
            chat_vet.get("detectedIntent") == "vet_health"
            and len(chat_vet.get("reply", "")) > 10
            and len(chat_vet.get("suggestedServices", [])) >= 1
            and len(chat_vet.get("quickActions", [])) >= 1,
            f"body={chat_vet}",
        )

        r = requests.post(
            f"{API_BASE}/api/ml/chat",
            json={"message": "Bảng giá dịch vụ tắm spa bao nhiêu tiền?"},
            timeout=10,
        )
        check("POST /api/ml/chat (price_inquiry) -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        chat_price = r.json()
        check(
            "ML chat price_inquiry intent",
            chat_price.get("detectedIntent") in ("price_inquiry", "grooming_spa")
            and chat_price.get("confidence", 0) > 0,
            f"body={chat_price}",
        )

        r = requests.post(
            f"{API_BASE}/api/ml/recommend-services",
            json={"petId": 1, "species": "Chó", "weightKg": 11.5, "ageMonths": 24, "notes": "Bé bị ngứa da, rụng lông"},
            timeout=10,
        )
        check("POST /api/ml/recommend-services -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        rec = r.json()
        check(
            "ML recommend-services returns category & recommendations",
            bool(rec.get("predictedCategorySlug"))
            and bool(rec.get("predictedCategoryName"))
            and len(rec.get("recommendations", [])) >= 1,
            f"body={rec}",
        )

        r = requests.post(
            f"{API_BASE}/api/ml/predict-sentiment",
            json={"text": "Dịch vụ rất tốt, bác sĩ tận tâm, bé cún rất vui vẻ!"},
            timeout=10,
        )
        check("POST /api/ml/predict-sentiment (positive) -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        sent_pos = r.json()
        check(
            "ML sentiment positive classification",
            sent_pos.get("isPositive") is True and sent_pos.get("sentiment") == "Tích cực",
            f"body={sent_pos}",
        )

        r = requests.post(
            f"{API_BASE}/api/ml/predict-sentiment",
            json={"text": "Thái độ phục vụ quá tệ, chờ đợi rất lâu và rất thất vọng."},
            timeout=10,
        )
        check("POST /api/ml/predict-sentiment (negative) -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        sent_neg = r.json()
        check(
            "ML sentiment negative classification",
            sent_neg.get("isPositive") is False and sent_neg.get("sentiment") == "Tiêu cực",
            f"body={sent_neg}",
        )

        r = requests.get(f"{API_BASE}/api/ml/status", headers=auth_headers(cust_a_token), timeout=10)
        check("Customer GET /api/ml/status -> 403", r.status_code == 403, f"status={r.status_code}")

        r = requests.get(f"{API_BASE}/api/ml/status", headers=auth_headers(admin_token), timeout=10)
        check("Admin GET /api/ml/status -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        ml_status = r.json()
        check(
            "ML status has 3 models & reviewSentimentSummary",
            "ML.NET" in ml_status.get("engine", "")
            and len(ml_status.get("models", [])) == 3
            and all(m.get("accuracy", 0) > 0 for m in ml_status["models"])
            and ml_status.get("reviewSentimentSummary", {}).get("totalReviews", 0) >= 1,
            f"status_body={ml_status}",
        )

        r = requests.post(f"{API_BASE}/api/ml/retrain", headers=auth_headers(admin_token), timeout=30)
        check("Admin POST /api/ml/retrain -> 200", r.status_code == 200, f"status={r.status_code} {r.text}")
        check(
            "ML retrain returns 3 models",
            len(r.json().get("models", [])) == 3,
            f"retrain={r.json()}",
        )

        ml_models_dir = os.path.abspath(
            os.path.join(os.path.dirname(__file__), "..", "PetCareHub.Api", "MLModels")
        )
        expected_zips = [
            "chat_intent_model.zip",
            "service_recommender_model.zip",
            "review_sentiment_model.zip",
        ]
        missing_zips = [f for f in expected_zips if not os.path.isfile(os.path.join(ml_models_dir, f))]
        check("MLModels/*.zip generated", len(missing_zips) == 0, f"missing={missing_zips} dir={ml_models_dir}")

    finally:
        # Best-effort cleanup in reverse order
        for desc, fn in reversed(cleanup_actions):
            try:
                fn()
            except Exception as exc:
                print(f"  [WARN] cleanup '{desc}': {exc}")

    print(f"\nAPI SMOKE SUMMARY: {PASSED} passed, {FAILED} failed")
    return 0 if FAILED == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
