# PetCare Hub — RESTful API Specification

**Base URL:** `http://localhost:5201`  
**Swagger UI:** `http://localhost:5201/swagger`  
**Swagger JSON:** `http://localhost:5201/swagger/v1/swagger.json`  
**JSON Naming Policy:** `camelCase` (`System.Text.Json.JsonNamingPolicy.CamelCase`)  
**Authentication:** Custom JWT Bearer (`Authorization: Bearer <token>`), scheme `"Bearer"`.

---

## Common Conventions & Status Codes

| Status | Meaning | Body |
|---|---|---|
| `200 OK` | Request succeeded | JSON object or array |
| `201 Created` | Resource created | Created DTO JSON |
| `204 No Content` | Delete succeeded | Empty body |
| `400 Bad Request` | Validation error or invalid state transition | ValidationProblemDetails / `{ "message": "..." }` |
| `401 Unauthorized` | Missing or invalid/expired JWT, or wrong login credentials | `{ "message": "..." }` |
| `403 Forbidden` | Authenticated user lacks required role or resource ownership | `{ "message": "..." }` |
| `404 Not Found` | Resource does not exist | `{ "message": "..." }` |
| `409 Conflict` | Duplicate email/slug/review, double-booking slot conflict, or FK dependency block | `{ "message": "..." }` |

**Valid Appointment Time Slots:**  
`["08:30", "09:30", "10:30", "13:30", "14:30", "15:30", "16:30"]`

**Valid Appointment Statuses:**  
`Pending` | `Confirmed` | `InProgress` | `Completed` | `Cancelled`

**Valid HealthRecord Types:**  
`Vaccination` | `Checkup` | `GroomingNote` | `Deworming`

**Valid User Roles:**  
`Customer` | `Staff` | `Admin`

**Valid Invoice Statuses / Payment Methods:**  
`Unpaid` | `Paid` | `Cancelled` — `Cash` | `Transfer`

---

## 1. Health Check (`/api/health`)

### `GET /api/health`
- **Auth:** `[AllowAnonymous]`
- **Response `200 OK`:**
```json
{
  "status": "Healthy",
  "database": "Connected",
  "timestamp": "2026-12-09T16:30:00Z"
}
```

---

## 2. Authentication (`/api/auth`)

### `POST /api/auth/register`
- **Auth:** `[AllowAnonymous]`
- **Request Body (`RegisterRequest`):**
```json
{
  "fullName": "Nguyễn Văn An",
  "email": "an.nguyen@example.com",
  "phone": "0909111222",
  "password": "Password123!"
}
```
- **Responses:**
  - `201 Created` (`AuthResponse`):
    ```json
    {
      "token": "<jwt>",
      "expiresAt": "2026-12-10T00:30:00Z",
      "user": {
        "id": 7,
        "fullName": "Nguyễn Văn An",
        "email": "an.nguyen@example.com",
        "phone": "0909111222",
        "role": "Customer",
        "avatarUrl": null,
        "specialization": null,
        "isActive": true,
        "createdAt": "2026-12-09T16:30:00Z"
      }
    }
    ```
  - `409 Conflict`: Email already registered.
  - `400 Bad Request`: Validation failure.

### `POST /api/auth/login`
- **Auth:** `[AllowAnonymous]`
- **Request Body (`LoginRequest`):**
```json
{
  "email": "khachhang@petcarehub.vn",
  "password": "Password123!"
}
```
- **Responses:**
  - `200 OK`: `AuthResponse` (`{ token, expiresAt, user }`)
  - `401 Unauthorized`: Invalid email/password or inactive account.

### `GET /api/auth/me`
- **Auth:** `[Authorize]`
- **Responses:**
  - `200 OK`: `UserProfileDto`
  - `401 Unauthorized`

### `PUT /api/auth/profile`
- **Auth:** `[Authorize]`
- **Request Body (`UpdateProfileRequest`):**
```json
{
  "fullName": "Đặng Thái Nguyên",
  "phone": "0909123456",
  "avatarUrl": "/images/pet-dog.svg",
  "specialization": null
}
```
- **Responses:**
  - `200 OK`: Updated `UserProfileDto`
  - `401 Unauthorized`

---

## 3. Service Categories (`/api/categories`)

### `GET /api/categories`
- **Auth:** `[AllowAnonymous]`
- **Query Params:** `includeInactive` (`bool`, default `false`)
- **Response `200 OK`:** Array of `CategoryDto`:
```json
[
  {
    "id": 1,
    "name": "Tắm & Grooming",
    "slug": "tam-grooming",
    "description": "...",
    "iconName": "scissors",
    "displayOrder": 1,
    "isActive": true,
    "serviceCount": 3
  }
]
```

### `GET /api/categories/{id}`
- **Auth:** `[AllowAnonymous]`
- **Responses:** `200 OK` (`CategoryDto`), `404 Not Found`

### `POST /api/categories`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`CreateCategoryRequest`):** `{ name, slug?, description?, iconName?, displayOrder, isActive }`
- **Responses:** `201 Created` (`CategoryDto`), `400`, `401`, `403`, `409` (duplicate slug)

### `PUT /api/categories/{id}`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`UpdateCategoryRequest`):** `{ name, slug?, description?, iconName?, displayOrder, isActive }`
- **Responses:** `200 OK` (`CategoryDto`), `400`, `401`, `403`, `404`, `409`

### `DELETE /api/categories/{id}`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Responses:** `204 No Content`, `401`, `403`, `404`, `409 Conflict` (if category has any services)

---

## 4. Services (`/api/services`)

### `GET /api/services`
- **Auth:** `[AllowAnonymous]`
- **Query Params:**
  - `categoryId` (`int?`)
  - `petType` (`string?`: `All` | `Dog` | `Cat` — when `Dog` or `Cat`, matches `PetTypeTarget == petType || PetTypeTarget == "All"`)
  - `search` (`string?`: matches `Name` or `Description`)
  - `minPrice` (`decimal?`), `maxPrice` (`decimal?`)
  - `featured` (`bool?`)
  - `includeInactive` (`bool`, default `false`)
  - `sort` (`string?`: `price_asc` | `price_desc` | `name` | `duration` | default `featured_desc`)
  - `page` (`int`, default `1`), `pageSize` (`int`, default `12`)
- **Response `200 OK` (`PagedResult<ServiceDto>`):**
```json
{
  "items": [
    {
      "id": 1,
      "categoryId": 1,
      "categoryName": "Tắm & Grooming",
      "name": "Tắm gội thảo dược & Vệ sinh cơ bản",
      "description": "...",
      "price": 180000,
      "durationMinutes": 45,
      "petTypeTarget": "All",
      "imageUrl": "/images/service-grooming.svg",
      "isFeatured": true,
      "isActive": true,
      "averageRating": 5.0,
      "reviewCount": 0,
      "createdAt": "2026-10-30T16:00:00Z"
    }
  ],
  "totalCount": 12,
  "page": 1,
  "pageSize": 12
}
```

### `GET /api/services/{id}`
- **Auth:** `[AllowAnonymous]`
- **Response `200 OK` (`ServiceDetailDto`):** All `ServiceDto` fields plus `recentReviews` (`ReviewDto[]`).
- **Error:** `404 Not Found`

### `POST /api/services`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`CreateServiceRequest`):** `{ categoryId, name, description?, price, durationMinutes, petTypeTarget, imageUrl?, isFeatured, isActive }`
- **Responses:** `201 Created` (`ServiceDto`), `400`, `401`, `403`, `404` (invalid category)

### `PUT /api/services/{id}`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`UpdateServiceRequest`):** same fields
- **Responses:** `200 OK` (`ServiceDto`), `400`, `401`, `403`, `404`

### `DELETE /api/services/{id}`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Rules:**
  - `409 Conflict` if referenced in active appointments (`Pending`, `Confirmed`, `InProgress`).
  - Soft-delete (`isActive = false`) if referenced in completed/cancelled appointments or reviews; hard-delete otherwise.
- **Responses:** `204 No Content`, `401`, `403`, `404`, `409`

---

## 5. Pets (`/api/pets`)

All endpoints require `[Authorize]`.

### `GET /api/pets`
- **Query Params:** `ownerId` (`int?`, Staff/Admin only), `species` (`string?`), `search` (`string?`), `includeInactive` (`bool`, default `false`)
- **Behavior:** `Customer` sees only their own pets (`ownerId == currentUserId`). `Staff` and `Admin` see all pets.
- **Response `200 OK`:** `PetDto[]` (`{ id, ownerId, ownerName, name, species, breed, gender, birthDate, weightKg, color, medicalNotes, avatarUrl, isActive, createdAt }`)

### `GET /api/pets/{id}`
- **Behavior:** `Customer` gets `403 Forbidden` if `pet.OwnerId != currentUserId`.
- **Response `200 OK` (`PetDetailDto`):** `PetDto` fields + `healthRecords` (`HealthRecordDto[]`) + `recentAppointments` (`AppointmentSummaryDto[]`).

### `POST /api/pets`
- **Request Body (`CreatePetRequest`):** `{ name, species, breed?, gender?, birthDate?, weightKg?, color?, medicalNotes?, avatarUrl?, ownerId? }`
- **Behavior:** `Customer` always assigns `ownerId = currentUserId`.
- **Response `201 Created`:** `PetDto`

### `PUT /api/pets/{id}`
- **Request Body (`UpdatePetRequest`):** `{ name, species, breed?, gender?, birthDate?, weightKg?, color?, medicalNotes?, avatarUrl?, isActive? }`
- **Responses:** `200 OK` (`PetDto`), `400`, `403`, `404`

### `DELETE /api/pets/{id}`
- **Rules:** `403` if Customer doesn't own pet; `409 Conflict` if pet has active appointments (`Pending`, `Confirmed`, `InProgress`). Soft-deletes if historical records exist, else hard-deletes.
- **Responses:** `204 No Content`, `403`, `404`, `409`

---

## 6. Appointments (`/api/appointments`)

### `GET /api/appointments/available-slots`
- **Auth:** `[AllowAnonymous]`
- **Query Params:** `date` (`YYYY-MM-DD`, required), `staffId` (`int?`)
- **Behavior:** Returns availability for the 7 slots `08:30, 09:30, 10:30, 13:30, 14:30, 15:30, 16:30`. Active appointments (`Pending`, `Confirmed`, `InProgress`) count against availability. When `staffId` is set, slot is unavailable if that staff already has >= 1 booking in that slot; when omitted, unavailable when `bookedCount >= activeStaffCount`.
- **Response `200 OK`:**
```json
[
  { "timeSlot": "08:30", "isAvailable": true, "bookedCount": 0 },
  { "timeSlot": "09:30", "isAvailable": false, "bookedCount": 1 }
]
```

### `GET /api/appointments`
- **Auth:** `[Authorize]`
- **Query Params:** `status`, `date`, `fromDate`, `toDate`, `staffId`, `petId`, `search`, `page` (default `1`), `pageSize` (default `20`)
- **Behavior:** `Customer` sees only own appointments; `Staff`/`Admin` sees all.
- **Response `200 OK`:** `PagedResult<AppointmentDto>`

### `GET /api/appointments/{id}`
- **Auth:** `[Authorize]`
- **Responses:** `200 OK` (`AppointmentDto`), `403` (Customer not owner), `404`

### `POST /api/appointments`
- **Auth:** `[Authorize]`
- **Request Body (`CreateAppointmentRequest`):**
```json
{
  "petId": 1,
  "staffId": 2,
  "appointmentDate": "2026-12-15",
  "timeSlot": "09:30",
  "serviceIds": [1, 4],
  "customerNotes": "Bé hơi sợ máy sấy."
}
```
- **Validation & Conflict Rules:**
  - `timeSlot` must be one of the 7 valid slots (`400` otherwise).
  - `petId` must exist (`404`) and belong to current user if `Customer` (`403`).
  - `serviceIds` must be non-empty and all valid active services (`400`).
  - **Double-booking check (`409 Conflict`):** rejects if the same `petId` OR the same `staffId` (when specified) already has an active appointment (`Pending`, `Confirmed`, `InProgress`) on `appointmentDate` + `timeSlot`.
  - Computes `totalPrice`, `totalDurationMinutes`, unique `bookingCode` (`PC-YYYYMMDD-XXX`), sets `status = "Pending"`.
- **Responses:** `201 Created` (`AppointmentDto`), `400`, `401`, `403`, `404`, `409`

### `PUT /api/appointments/{id}`
- **Auth:** `[Authorize]`
- **Request Body (`UpdateAppointmentRequest`):** `{ staffId?, appointmentDate, timeSlot, serviceIds?, customerNotes? }`
- **Rules:** Only allowed while `Pending` or `Confirmed` (`400` otherwise). `Customer` must own appointment (`403`). Runs same double-booking conflict check excluding `id` (`409`).
- **Responses:** `200 OK` (`AppointmentDto`), `400`, `403`, `404`, `409`

### `PATCH /api/appointments/{id}/status`
- **Auth:** `[Authorize]`
- **Request Body (`UpdateAppointmentStatusRequest`):** `{ status, staffId?, staffNotes? }`
- **Rules:**
  - `Customer`: may ONLY set `status = "Cancelled"` and ONLY when current status is `Pending` or `Confirmed` (`403`/`400` otherwise).
  - `Staff`/`Admin`: may transition `Pending -> Confirmed|Cancelled`, `Confirmed -> InProgress|Cancelled`, `InProgress -> Completed|Cancelled`, and assign `staffId` / `staffNotes`. Cannot change from `Completed` or `Cancelled` (`400`).
  - Khi chuyển sang `Completed`, API tự sinh 1 hóa đơn `Unpaid` với `totalAmount = totalPrice` (xem mục 14). Mỗi lịch hẹn chỉ có 1 hóa đơn.
- **Responses:** `200 OK` (`AppointmentDto`), `400`, `403`, `404`

### `DELETE /api/appointments/{id}`
- **Auth:** `[Authorize]`
- **Rules:** `Admin` can delete any; `Customer` can delete own ONLY if `Pending` or `Cancelled` (`403`/`400` otherwise). `409` if referenced by health records, reviews or an invoice.
- **Responses:** `204 No Content`, `400`, `403`, `404`, `409`

---

## 7. Health Records (`/api/health-records`)

All endpoints require `[Authorize]`.

### `GET /api/health-records`
- **Query Params:** `petId` (`int?`), `recordType` (`string?`), `upcomingOnly` (`bool`, default `false`)
- **Behavior:** `Customer` sees records only for their own pets (`403` if querying another customer's `petId`). `upcomingOnly=true` filters `nextDueDate >= today` ordered ascending.
- **Response `200 OK`:** `HealthRecordDto[]`

### `GET /api/health-records/{id}`
- **Responses:** `200 OK` (`HealthRecordDto`), `403` (Customer not pet owner), `404`

### `POST /api/health-records`
- **Request Body (`CreateHealthRecordRequest`):** `{ petId, appointmentId?, recordType, title, diagnosis?, treatment?, weightKg?, nextDueDate? }`
- **Behavior:** `Staff`/`Admin` can create for any pet (`staffId = currentUserId`); `Customer` can create only for their own pet (`403` otherwise, `staffId = null`).
- **Responses:** `201 Created` (`HealthRecordDto`), `400`, `403`, `404`

### `PUT /api/health-records/{id}`
- **Auth:** `[Authorize(Roles = "Staff,Admin")]`
- **Request Body (`UpdateHealthRecordRequest`):** `{ recordType, title, diagnosis?, treatment?, weightKg?, nextDueDate? }`
- **Responses:** `200 OK` (`HealthRecordDto`), `400`, `403`, `404`

### `DELETE /api/health-records/{id}`
- **Auth:** `[Authorize(Roles = "Staff,Admin")]`
- **Responses:** `204 No Content`, `403`, `404`

---

## 8. Reviews (`/api/reviews`)

### `GET /api/reviews`
- **Auth:** `[AllowAnonymous]`
- **Query Params:** `serviceId` (`int?`), `rating` (`int?`)
- **Response `200 OK`:** `ReviewDto[]`

### `POST /api/reviews`
- **Auth:** `[Authorize]`
- **Request Body (`CreateReviewRequest`):** `{ appointmentId, serviceId?, rating, comment? }`
- **Rules:** Appointment must exist (`404`), belong to current customer (`403`), have `status == "Completed"` (`400`), and not already have a review (`409 Conflict`). If `serviceId` is omitted, defaults to the appointment's first item `ServiceId`.
- **Responses:** `201 Created` (`ReviewDto`), `400`, `403`, `404`, `409`

### `DELETE /api/reviews/{id}`
- **Auth:** `[Authorize]`
- **Rules:** Only `Admin` or the review's `CustomerId` owner (`403` otherwise).
- **Responses:** `204 No Content`, `403`, `404`

---

## 9. Users (`/api/users`)

### `GET /api/users/staff`
- **Auth:** `[AllowAnonymous]`
- **Response `200 OK`:** `StaffSummaryDto[]` (active users with `role == "Staff"`).

### `GET /api/users`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Query Params:** `role` (`string?`), `search` (`string?`)
- **Response `200 OK`:** `UserListDto[]`

### `PATCH /api/users/{id}/role`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`UpdateUserRoleRequest`):** `{ role, isActive?, specialization? }`
- **Responses:** `200 OK` (`UserListDto`), `400`, `403`, `404`

---

## 10. Dashboard (`/api/dashboard/summary`)

### `GET /api/dashboard/summary`
- **Auth:** `[Authorize(Roles = "Admin,Staff")]`
- **Response `200 OK` (`DashboardSummaryDto`):**
```json
{
  "totalRevenue": 2930000,
  "todayAppointments": 2,
  "pendingAppointments": 1,
  "totalPets": 6,
  "totalCustomers": 2,
  "averageRating": 4.8,
  "collectedRevenue": 2490000,
  "occupiedRooms": 1,
  "statusBreakdown": [
    { "status": "Pending", "count": 1 },
    { "status": "Confirmed", "count": 1 },
    { "status": "InProgress", "count": 1 },
    { "status": "Completed", "count": 5 },
    { "status": "Cancelled", "count": 1 }
  ],
  "topServices": [
    { "serviceId": 12, "serviceName": "Liệu trình Spa bùn khoáng & Massage thư giãn", "bookingCount": 1, "totalRevenue": 850000 }
  ],
  "revenueByDay": [
    { "date": "2026-12-03", "label": "03/12", "revenue": 0, "appointmentCount": 0 }
  ],
  "upcomingReminders": [],
  "recentAppointments": []
}
```
- `totalRevenue`: tổng `totalPrice` các lịch hẹn `Completed` (giữ nguyên như cũ).
- `collectedRevenue`: tổng `totalAmount` các hóa đơn `Paid` (tiền đã thu thực tế, gồm cả lịch hẹn và lưu trú).
- `occupiedRooms`: số phòng đang có lượt lưu trú `CheckedIn`.

---

## 11. Machine Learning - ML.NET (`/api/ml`)

Engine: **ML.NET (`Microsoft.ML 5.0.1` - 100% C#)** with 3 trained `.zip` models stored under `PetCareHub.Api/MLModels/`:
- `chat_intent_model.zip` (`SdcaMaximumEntropy` + `FeaturizeText`)
- `service_recommender_model.zip` (`SdcaMaximumEntropy` + `OneHotEncoding` + `NormalizeMinMax` + `FeaturizeText`)
- `review_sentiment_model.zip` (`SdcaLogisticRegression` + `FeaturizeText`)

### `POST /api/ml/chat`
- **Auth:** `[AllowAnonymous]`
- **Request Body (`MlChatRequest`):** `{ "message": "Chó bị ngứa da nên chọn dịch vụ nào?", "petSpecies": "Chó" }` (`petSpecies` optional)
- **Response `200 OK` (`MlChatResponse`):**
```json
{
  "reply": "...",
  "detectedIntent": "vet_health",
  "intentLabel": "Khám & Điều trị Thú y",
  "confidence": 0.91,
  "suggestedServices": [
    {
      "serviceId": 4,
      "name": "Khám sức khỏe tổng quát định kỳ",
      "categoryName": "Khám & Điều trị Thú y",
      "price": 200000,
      "durationMinutes": 40,
      "imageUrl": "/images/service-vet.svg"
    }
  ],
  "quickActions": [
    { "label": "Đặt lịch khám ngay", "url": "/Bookings/Create" }
  ]
}
```
- **Intents:** `greeting`, `price_inquiry`, `grooming_spa`, `vet_health`, `vaccination`, `pet_hotel`, `booking_slots`, `staff_info`.

### `POST /api/ml/recommend-services`
- **Auth:** `[AllowAnonymous]`
- **Request Body (`MlRecommendRequest`):** `{ "petId"?: 1, "species"?: "Chó", "weightKg"?: 11.5, "ageMonths"?: 24, "notes"?: "bé hay gãi ngứa da" }`
- **Behavior:** When `petId` is supplied, looks up pet profile (`Species`, `WeightKg`, `BirthDate`, `MedicalNotes`) from DB for omitted fields (`404` if `petId` not found).
- **Response `200 OK` (`MlRecommendResponse`):**
```json
{
  "predictedCategorySlug": "kham-dieu-tri-thu-y",
  "predictedCategoryName": "Khám & Điều trị Thú y",
  "confidence": 0.88,
  "explanation": "...",
  "recommendations": [
    {
      "serviceId": 4,
      "name": "Khám sức khỏe tổng quát định kỳ",
      "categoryName": "Khám & Điều trị Thú y",
      "price": 200000,
      "durationMinutes": 40,
      "imageUrl": "/images/service-vet.svg",
      "score": 0.91,
      "reason": "..."
    }
  ]
}
```

### `POST /api/ml/predict-sentiment`
- **Auth:** `[AllowAnonymous]`
- **Request Body (`MlSentimentRequest`):** `{ "text": "Bác sĩ khám rất nhẹ nhàng và tận tâm" }`
- **Response `200 OK` (`MlSentimentResponse`):**
```json
{
  "text": "Bác sĩ khám rất nhẹ nhàng và tận tâm",
  "isPositive": true,
  "sentiment": "Tích cực",
  "probability": 0.94,
  "score": 2.75
}
```

### `GET /api/ml/status`
- **Auth:** `[Authorize(Roles = "Admin,Staff")]`
- **Response `200 OK` (`MlStatusResponse`):** Returns `engine`, `trainedAt`, `models` (name, algorithm, trainingSamples, accuracy, macroAccuracy, f1Score, modelFile), and `reviewSentimentSummary` (totalReviews, positiveCount, negativeCount, positiveRate, analyzedReviews).

### `POST /api/ml/retrain`
- **Auth:** `[Authorize(Roles = "Admin,Staff")]`
- **Behavior:** Retrains all 3 ML.NET models from curated + live DB data, re-evaluates 80/20 holdout metrics, overwrites `MLModels/*.zip`, and returns updated `MlStatusResponse`.


---

## 12. Pet Hotel - Rooms (`/api/pet-rooms`)

Kiến trúc module: `PetRoomsController` → `IBoardingService` (nghiệp vụ) → `IPetRoomRepository` / `IBoardingRepository` (EF Core) → SQL Server.

`PetRoomDto`: `{ id, code, name, roomType, pricePerNight, description?, imageUrl?, status, isActive, isBookedToday }`
- `roomType`: `Chó nhỏ` | `Chó lớn` | `Mèo`
- `status`: `Available` | `Maintenance`

### `GET /api/pet-rooms`
- **Auth:** Public. `includeInactive=true` chỉ có tác dụng với `Staff`/`Admin`.
- **Query:** `roomType?`, `includeInactive?`
- **Responses:** `200 OK` (`PetRoomDto[]`)

### `GET /api/pet-rooms/{id}`
- **Auth:** Public
- **Responses:** `200 OK` (`PetRoomDto`), `404`

### `GET /api/pet-rooms/available`
- **Auth:** Public
- **Query:** `checkIn` (YYYY-MM-DD), `checkOut` (YYYY-MM-DD), `petId?`
- **Rules:** Trả về phòng đang hoạt động, `status = Available`, không có lượt lưu trú `Pending|Confirmed|CheckedIn` giao với khoảng `[checkIn, checkOut)`. Có `petId` thì lọc thêm theo loại phòng phù hợp với thú cưng.
- **Responses:** `200 OK` (`PetRoomDto[]`), `400` (thiếu/sai ngày), `404` (không thấy thú cưng)

### `POST /api/pet-rooms` · `PUT /api/pet-rooms/{id}`
- **Auth:** `Admin`
- **Request Body (`CreatePetRoomRequest`):** `{ code, name, roomType, pricePerNight, description?, imageUrl?, status, isActive }`
- **Rules:** `code` được chuẩn hóa in hoa và phải duy nhất (`409`).
- **Responses:** `201 Created` / `200 OK` (`PetRoomDto`), `400`, `404`, `409`

### `DELETE /api/pet-rooms/{id}`
- **Auth:** `Admin`
- **Rules:** Không xóa phòng đã có lịch sử lưu trú (`409`), thay vào đó đặt `isActive = false`.
- **Responses:** `204 No Content`, `404`, `409`

---

## 13. Pet Hotel - Boardings (`/api/boardings`)

`BoardingDto`: `{ id, boardingCode, customerId, customerName, customerPhone?, petId, petName, petSpecies, roomId, roomCode, roomName, roomType, checkInDate, checkOutDate, nights, pricePerNight, totalPrice, status, customerNotes?, staffNotes?, actualCheckInAt?, actualCheckOutAt?, createdAt, updatedAt }`
- `status`: `Pending` → `Confirmed` → `CheckedIn` → `CheckedOut`, hoặc `Cancelled`
- `boardingCode`: `BD-YYYYMMDD-XXX` (theo ngày nhận phòng)

### `GET /api/boardings`
- **Auth:** `[Authorize]`. `Customer` chỉ thấy lượt của mình; `Staff`/`Admin` thấy tất cả.
- **Query:** `status?`, `search?` (mã lưu trú, tên khách, tên bé, mã phòng), `page=1`, `pageSize=10`
- **Responses:** `200 OK` (`PagedResult<BoardingDto>`)

### `GET /api/boardings/{id}`
- **Auth:** `[Authorize]` (Customer phải là chủ, `403`)
- **Responses:** `200 OK` (`BoardingDto`), `403`, `404`

### `POST /api/boardings`
- **Auth:** `[Authorize]`
- **Request Body (`CreateBoardingRequest`):** `{ petId, roomId, checkInDate, checkOutDate, customerNotes? }`
- **Rules:**
  - `checkInDate` không ở quá khứ; `checkOutDate > checkInDate`; tối đa 30 đêm (`400`).
  - `Customer` chỉ đặt cho thú cưng của mình (`403`); `Staff`/`Admin` đặt hộ được.
  - Phòng phải hoạt động và `Available` (`400`/`404`).
  - Loại phòng phù hợp: Mèo → phòng `Mèo`; Chó → phòng Chó, chó trên 10kg bắt buộc `Chó lớn`; loài khác → phòng bất kỳ (`400`).
  - Không trùng phòng và không trùng lịch của cùng một thú cưng (`409`). Ngày trả của lượt trước trùng ngày nhận của lượt sau thì hợp lệ.
  - `nights = checkOutDate - checkInDate`, `totalPrice = nights × pricePerNight` (chốt giá tại thời điểm đặt).
- **Responses:** `201 Created` (`BoardingDto`), `400`, `403`, `404`, `409`

### `PATCH /api/boardings/{id}/status`
- **Auth:** `[Authorize]`
- **Request Body (`UpdateBoardingStatusRequest`):** `{ status, staffNotes? }`
- **Rules:**
  - `Customer`: chỉ được `Cancelled` lượt của mình khi đang `Pending` hoặc `Confirmed`.
  - `Staff`/`Admin`: `Pending → Confirmed|Cancelled`, `Confirmed → CheckedIn|Cancelled`, `CheckedIn → CheckedOut`. Chỉ check-in khi đã tới `checkInDate`. Ghi nhận `actualCheckInAt` / `actualCheckOutAt`.
  - Khi chuyển sang `CheckedOut`, API tự sinh 1 hóa đơn `Unpaid` với `totalAmount = totalPrice` (xem mục 14). Mỗi lượt lưu trú chỉ có 1 hóa đơn.
- **Responses:** `200 OK` (`BoardingDto`), `400`, `403`, `404`

---

## 14. Invoices - Thanh toán / Hóa đơn (`/api/invoices`)

Kiến trúc module: `InvoicesController` → `IInvoiceService` (nghiệp vụ) → `IInvoiceRepository` (EF Core) → SQL Server.
Bảng `Invoices` trên database cũ được tạo bởi `Data/InvoiceSchemaInitializer.cs` (chạy sau `HotelSchemaInitializer`).

**Tự sinh hóa đơn** (không có endpoint tạo tay):
- `PATCH /api/appointments/{id}/status` sang `Completed` → hóa đơn cho lịch hẹn.
- `PATCH /api/boardings/{id}/status` sang `CheckedOut` → hóa đơn cho lượt lưu trú.
- Hóa đơn sinh ra ở trạng thái `Unpaid`, `totalAmount` lấy từ `totalPrice` của nguồn. Gọi lại không tạo trùng: mỗi nguồn chỉ 1 hóa đơn (unique index có điều kiện trên `AppointmentId` và `BoardingId`).
- `invoiceCode`: `HD-YYYYMMDD-XXX` theo ngày tạo hóa đơn, duy nhất.
- Ràng buộc DB `CK_Invoices_Source`: đúng 1 trong 2 cột `AppointmentId`, `BoardingId` có giá trị.

`InvoiceDto`: `{ id, invoiceCode, customerId, customerName, customerPhone?, customerEmail, sourceType, appointmentId?, boardingId?, sourceCode, petName, serviceDate, totalAmount, status, paymentMethod?, paidAt?, collectedByStaffId?, collectedByStaffName?, notes?, createdAt, updatedAt }`
- `sourceType`: `Appointment` | `Boarding`; `sourceCode`: mã lịch hẹn `PC-...` hoặc mã lưu trú `BD-...`
- `serviceDate`: ngày hẹn (lịch hẹn) hoặc ngày trả phòng (lưu trú)

`InvoiceDetailDto` = `InvoiceDto` + `{ petSpecies, staffName?, lines: [{ description, unit, quantity, unitPrice, amount }] }`
- Lịch hẹn: mỗi dịch vụ 1 dòng (`unit = "lượt"`). Lưu trú: 1 dòng tính theo đêm (`unit = "đêm"`).

### `GET /api/invoices`
- **Auth:** `[Authorize]`. `Customer` chỉ thấy hóa đơn của mình; `Staff`/`Admin` thấy tất cả.
- **Query:** `status?` (`Unpaid|Paid|Cancelled`), `search?` (mã hóa đơn, mã lịch hẹn/lưu trú, tên/SĐT khách, tên bé), `page=1`, `pageSize=10` (tối đa 100)
- **Sắp xếp:** mới tạo trước.
- **Responses:** `200 OK` (`PagedResult<InvoiceDto>`)

### `GET /api/invoices/{id}`
- **Auth:** `[Authorize]` (Customer phải là chủ hóa đơn, `403`)
- **Responses:** `200 OK` (`InvoiceDetailDto`), `403`, `404`

### `PATCH /api/invoices/{id}/pay`
- **Auth:** `[Authorize(Roles = "Staff,Admin")]`
- **Request Body (`PayInvoiceRequest`):** `{ "paymentMethod": "Cash", "notes": "Mã GD 123456" }` (`notes` tùy chọn, tối đa 500 ký tự)
- **Rules:** Chỉ thu tiền hóa đơn `Unpaid` (`400` nếu đã `Paid` hoặc `Cancelled`). Ghi `status = Paid`, `paymentMethod`, `paidAt = now`, `collectedByStaffId = người đang đăng nhập`. Hóa đơn `Paid` không được sửa hay hủy.
- **Responses:** `200 OK` (`InvoiceDetailDto`), `400`, `401`, `403`, `404`

### `PATCH /api/invoices/{id}/cancel`
- **Auth:** `[Authorize(Roles = "Admin")]`
- **Request Body (`CancelInvoiceRequest`):** `{ "reason": "Khách được miễn phí do lỗi lịch hẹn" }` (bắt buộc, tối đa 500 ký tự)
- **Rules:** Chỉ hủy hóa đơn `Unpaid` (`400` nếu `Paid` hoặc đã `Cancelled`). Lý do được lưu vào `notes`. Hóa đơn đã hủy không thu tiền được và nguồn không sinh hóa đơn mới.
- **Responses:** `200 OK` (`InvoiceDetailDto`), `400`, `401`, `403`, `404`
