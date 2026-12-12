# PetCare Hub — Hệ thống Đặt lịch & Quản lý Chăm sóc Thú cưng

**PetCare Hub** là đồ án nhóm (**Đặng Thái Nguyên & Trần Đình Nguyên**) xây dựng trên **ASP.NET Core .NET 10** theo kiến trúc tách biệt **Backend RESTful API (`PetCareHub.Api`)** và **Frontend MVC (`PetCareHub.AppWeb`)**, phục vụ đặt lịch chăm sóc thú cưng (Tắm & Grooming, Khám & Điều trị Thú y, Tiêm phòng & Xét nghiệm, Khách sạn Thú cưng, Spa & Huấn luyện) cùng hồ sơ sức khỏe, bảng điều khiển quản trị và Machine Learning (`ML.NET`).

---

## 1. Kiến trúc hệ thống

```
┌─────────────────────────────────┐        HTTP + JSON + JWT Bearer       ┌─────────────────────────────────┐
│     PetCareHub.AppWeb (.NET 10) │ ────────────────────────────────────► │      PetCareHub.Api (.NET 10)   │
│     http://localhost:5202       │                                       │      http://localhost:5201      │
│                                 │ ◄──────────────────────────────────── │                                 │
│  - ASP.NET Core MVC + Razor     │   Typed HttpClient (PetCareApiClient) │  - RESTful API Controllers      │
│  - HTTP Session (JWT & Profile) │   + Client-side fetch() (Slots, Pet)  │  - Custom JWT Bearer Auth       │
│  - KHÔNG truy cập DB trực tiếp  │                                       │  - EF Core + SQL Server Express │
└─────────────────────────────────┘                                       └────────────────┬────────────────┘
                                                                                           │
                                                                                           ▼
                                                                          ┌─────────────────────────────────┐
                                                                          │   SQL Server Express            │
                                                                          │   Database: dbPetCareHub        │
                                                                          └─────────────────────────────────┘
```

### Nguyên tắc kiến trúc
- **`PetCareHub.AppWeb`** **không** tham chiếu EF Core hay `SqlClient`, **không** kết nối trực tiếp cơ sở dữ liệu. Toàn bộ dữ liệu được giao tiếp qua `PetCareApiClient` (`IHttpClientFactory`) và `fetch()` tới `http://localhost:5201/api/...`.
- **`PetCareHub.Api`** xử lý toàn bộ nghiệp vụ, kiểm tra xung đột khung giờ (double-booking), phân quyền (`Customer`, `Staff`, `Admin`), sinh mã đặt lịch `PC-YYYYMMDD-XXX`, mã hóa đơn `HD-YYYYMMDD-XXX`, và cung cấp tài liệu OpenAPI tại `/swagger`.

### Cấu trúc thư mục
- `PetCareHub.slnx` — Solution tổng hợp 2 project.
- `PetCareHub.Api/` — RESTful API (`Controllers/`, `Services/`, `Repositories/`, `Data/`, `DTOs/`, `Models/`, `Auth/`, `appsettings.json`). Module Khách sạn và Hóa đơn tách 3 lớp Controller → Service → Repository.
- `PetCareHub.AppWeb/` — Web MVC (`Controllers/`, `Models/`, `Services/PetCareApiClient.cs`, `Views/`, `wwwroot/`).
- `database/dbPetCareHub.sql` — Script SQL Server tạo schema & dữ liệu mẫu (idempotent).
- `docs/API_SPEC.md` — Đặc tả chi tiết tất cả API endpoints, request/response DTO và mã trạng thái.
- `run-all.ps1` — Script PowerShell khởi động đồng thời API (5201) và App_Web (5202).

---

## 2. Yêu cầu môi trường & Cài đặt Database

### Yêu cầu
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server / SQL Server Express (`.\SQLEXPRESS`)
- PowerShell 5.1+ (Windows)

### Cấu hình Database
Chuỗi kết nối mặc định trong `PetCareHub.Api/appsettings.json`:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=dbPetCareHub;User Id=sa;Password=12345;Encrypt=True;TrustServerCertificate=True;"
}
```
Bạn có thể khởi tạo database theo 1 trong 2 cách:
1. **Tự động khi chạy API:** `DbInitializer.InitializeAsync()` tự động tạo database `dbPetCareHub` và seed dữ liệu mẫu (6 users, 5 danh mục, 12 dịch vụ, thú cưng, lịch hẹn, hồ sơ sức khỏe, đánh giá) nếu bảng `Users` đang trống. Với database đã có từ trước, `HotelSchemaInitializer` và `InvoiceSchemaInitializer` tự bổ sung bảng `PetRooms`, `Boardings`, `Invoices` và seed phòng, lượt lưu trú, hóa đơn cho các lịch hẹn `Completed` / lượt lưu trú `CheckedOut` sẵn có (một phần đã thu, một phần chờ thu).
2. **Chạy script SQL thủ công (tùy chọn):**
   ```powershell
   sqlcmd -S .\SQLEXPRESS -U sa -P 12345 -C -i .\database\dbPetCareHub.sql
   ```

---

## 3. Hướng dẫn chạy dự án

### Cách 1: Chạy nhanh bằng `run-all.ps1` (Khuyến nghị)
Mở PowerShell tại thư mục gốc dự án và chạy:
```powershell
.\run-all.ps1
```
Script sẽ build `PetCareHub.slnx` và mở 2 cửa sổ PowerShell riêng biệt cho API và App_Web (hoặc dùng `.\run-all.ps1 -Background` để chạy dạng PowerShell Jobs).

### Cách 2: Chạy thủ công từng project
Mở 2 terminal PowerShell riêng:

**Terminal 1 — Khởi động RESTful API (`5201`):**
```powershell
dotnet run --project .\PetCareHub.Api\PetCareHub.Api.csproj --urls "http://localhost:5201"
```

**Terminal 2 — Khởi động App_Web (`5202`):**
```powershell
dotnet run --project .\PetCareHub.AppWeb\PetCareHub.AppWeb.csproj --urls "http://localhost:5202"
```

### Địa chỉ truy cập
- **Trang chủ App_Web:** http://localhost:5202
- **RESTful API Base URL:** http://localhost:5201
- **Swagger API Documentation:** http://localhost:5201/swagger
- **Health Check:** http://localhost:5201/api/health

---

## 4. Tài khoản Demo (Mật khẩu chung: `Password123!`)

Trang `/Account/Login` hỗ trợ **nút đăng nhập nhanh 1-click** cho 3 vai trò chính:

| Vai trò | Họ tên | Email | Quyền hạn |
|---|---|---|---|
| **Admin** | Đặng Thái Nguyên | `admin@petcarehub.vn` | Toàn quyền quản trị (Dashboard, Lịch hẹn, Dịch vụ/Danh mục, Hồ sơ y tế, Phân quyền User) |
| **Staff** | BS. Trần Đình Nguyên | `bs.minh@petcarehub.vn` | Dashboard, Xử lý lịch hẹn, Thêm/Sửa hồ sơ sức khỏe |
| **Staff** | Lê Thị Ngọc Lan | `spa.lan@petcarehub.vn` | Chuyên viên Grooming & Spa |
| **Staff** | BS. Phạm Gia Hùng | `bs.hung@petcarehub.vn` | Bác sĩ thú y - Ngoại khoa & Dinh dưỡng |
| **Customer** | Đặng Thái Nguyên | `khachhang@petcarehub.vn` | Quản lý thú cưng, Đặt lịch, Theo dõi/Đổi/Hủy lịch, Đánh giá |
| **Customer** | Trần Đình Nguyên | `hoa.nguyen@petcarehub.vn` | Khách hàng mẫu |

---

## 5. Tóm tắt RESTful API (`http://localhost:5201`)

Xem đặc tả đầy đủ tại [`docs/API_SPEC.md`](docs/API_SPEC.md).

| Nhóm | Endpoints chính | Quyền |
|---|---|---|
| **Health** | `GET /api/health` | Công khai |
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me`, `PUT /api/auth/profile` | Công khai / `[Authorize]` |
| **Categories** | `GET /api/categories`, `GET /api/categories/{id}`, `POST/PUT/DELETE /api/categories` | Công khai / `Admin` |
| **Services** | `GET /api/services` (lọc, tìm kiếm, sắp xếp, phân trang), `GET /api/services/{id}`, `POST/PUT/DELETE` | Công khai / `Admin` |
| **Pets** | `GET/POST/PUT/DELETE /api/pets`, `GET /api/pets/{id}` (kèm `healthRecords` & `recentAppointments`) | `[Authorize]` (kiểm tra sở hữu) |
| **Appointments** | `GET /api/appointments/available-slots`, `GET/POST/PUT/DELETE /api/appointments`, `PATCH /api/appointments/{id}/status` | Công khai (`available-slots`) / `[Authorize]` |
| **HealthRecords** | `GET /api/health-records` (`petId`, `recordType`, `upcomingOnly`), `POST/PUT/DELETE` | `[Authorize]` / `Staff,Admin` |
| **Reviews** | `GET /api/reviews`, `POST/DELETE /api/reviews` | Công khai / `[Authorize]` |
| **Users** | `GET /api/users/staff`, `GET /api/users`, `PATCH /api/users/{id}/role` | Công khai (`staff`) / `Admin` |
| **Pet Hotel** | `GET /api/pet-rooms`, `GET /api/pet-rooms/available`, `POST/PUT/DELETE /api/pet-rooms`, `GET/POST /api/boardings`, `PATCH /api/boardings/{id}/status` | Công khai (xem phòng) / `[Authorize]` / `Admin` (quản lý phòng) |
| **Invoices** | `GET /api/invoices`, `GET /api/invoices/{id}`, `PATCH /api/invoices/{id}/pay`, `PATCH /api/invoices/{id}/cancel` | `[Authorize]` (Customer chỉ xem của mình) / `Staff,Admin` (thu tiền) / `Admin` (hủy) |
| **Dashboard** | `GET /api/dashboard/summary` | `Admin,Staff` |
| **Machine Learning** | `POST /api/ml/chat`, `POST /api/ml/recommend-services`, `POST /api/ml/predict-sentiment`, `GET /api/ml/status`, `POST /api/ml/retrain` | Công khai (`chat`, `recommend`, `sentiment`) / `Admin,Staff` (`status`, `retrain`) |

---

## 6. Tính năng App_Web (`http://localhost:5202`)

- **Trang chủ (`/`)**: Hero banner, số liệu trực tiếp từ API, 5 nhóm dịch vụ nổi bật, dịch vụ yêu thích, đội ngũ bác sĩ/chuyên viên, đánh giá khách hàng, footer kèm liên kết Swagger.
- **Danh mục & Chi tiết Dịch vụ (`/Services`, `/Services/Details/{id}`)**: Lọc theo danh mục, đối tượng (`Chó`, `Mèo`), từ khóa, sắp xếp theo giá/thời lượng/tên, phân trang, xem đánh giá và đặt lịch trực tiếp.
- **Đặt lịch 3 bước (`/Bookings/Create`)**:
  - Tích hợp hộp **Gợi ý dịch vụ bằng AI (ML.NET)** cho phép nhập triệu chứng/nhu cầu và chọn nhanh dịch vụ gợi ý.
  - Bước 1: Chọn thú cưng (hoặc thêm nhanh thú cưng qua modal gọi API).
  - Bước 2: Chọn nhiều dịch vụ + chuyên viên phụ trách, tự động tính tổng tiền và thời lượng.
  - Bước 3: Chọn ngày & khung giờ trống theo thời gian thực (`GET /api/appointments/available-slots`), ghi chú và nhận mã `BookingCode`.
- **Theo dõi Lịch hẹn (`/Bookings`)**: Lọc theo trạng thái (`Chờ xác nhận`, `Đã xác nhận`, `Đang thực hiện`, `Hoàn thành`, `Đã hủy`), đổi lịch hẹn, hủy lịch, và gửi đánh giá sao cho lịch hẹn đã hoàn thành.
- **Hồ sơ Thú cưng (`/Pets`, `/Pets/Details/{id}`)**: Quản lý danh sách thú cưng (Thêm/Sửa/Xóa), xem gợi ý chăm sóc AI (ML.NET) riêng cho từng bé, sổ sức khỏe timeline và lịch hẹn gần đây.
- **Khách sạn Thú cưng (`/Hotel`, `/Hotel/MyStays`)**: Tìm phòng trống theo khoảng ngày và thú cưng (lọc theo loài/cân nặng), đặt phòng tính tiền theo đêm, theo dõi và hủy lượt lưu trú.
- **Hóa đơn (`/Invoices`, `/Invoices/Details/{id}`)**: Khách xem hóa đơn của mình theo trạng thái (`Chờ thanh toán`, `Đã thanh toán`, `Đã hủy`) và mở bản chi tiết dạng in được (nút **In hóa đơn**, ẩn menu/footer khi in).
- **ChatBox Trợ lý AI nổi (Mọi trang)**: Widget góc phải dưới màn hình tư vấn giá, dịch vụ, triệu chứng, bác sĩ và khung giờ trống theo thời gian thực qua `POST /api/ml/chat`.
- **Quản trị (`/Admin/*`)**:
  - `/Admin/Dashboard`: 8 KPI tổng quan (gồm **Doanh thu đã thu** từ hóa đơn `Paid` và **Phòng đang có khách**), biểu đồ SVG doanh thu 7 ngày, phân bổ trạng thái lịch hẹn, top dịch vụ, nhắc lịch tiêm phòng.
  - `/Admin/Appointments`: Lọc, tìm kiếm, chuyển trạng thái quy trình (`Xác nhận` → `Bắt đầu` → `Hoàn thành` / `Hủy`), phân công chuyên viên, thêm nhanh hồ sơ y tế.
  - `/Admin/Services`: CRUD đầy đủ cho Danh mục & Dịch vụ (dành cho `Admin`).
  - `/Admin/HealthRecords`: Tra cứu & CRUD hồ sơ sức khỏe, lọc lịch nhắc sắp tới.
  - `/Admin/Boardings`, `/Admin/Rooms`: Xác nhận, check-in, check-out lượt lưu trú; CRUD phòng lưu trú (thêm/sửa/xóa chỉ `Admin`).
  - `/Admin/Invoices`: Lọc theo trạng thái, tìm kiếm, **Thu tiền** (chọn Tiền mặt / Chuyển khoản, ghi chú), **Hủy hóa đơn** chưa thu kèm lý do (chỉ `Admin`), xem/in hóa đơn.

### Kịch bản demo Thanh toán / Hóa đơn
1. Đăng nhập Staff (`bs.minh@petcarehub.vn`) → `/Admin/Appointments` → chuyển một lịch hẹn `Đang thực hiện` sang **Hoàn thành**.
2. Vào `/Admin/Invoices` → thấy hóa đơn mới `HD-YYYYMMDD-XXX` ở trạng thái **Chờ thanh toán** với đúng tổng tiền lịch hẹn.
3. Chọn **Tiền mặt** hoặc **Chuyển khoản** → bấm **Thu tiền** → hóa đơn chuyển **Đã thanh toán**, ghi người thu và giờ thu.
4. Mở `/Admin/Dashboard` → KPI **Doanh thu đã thu** tăng đúng số tiền vừa thu.
5. `/Admin/Boardings` → **Trả bé (Check-out)** lượt đang lưu trú → có hóa đơn lưu trú mới (tính theo đêm), KPI **Phòng đang có khách** giảm.
6. Đăng nhập Customer (`khachhang@petcarehub.vn`) → menu **Hóa đơn** → chỉ thấy hóa đơn của mình → **Xem & in hóa đơn**.
  - `/Admin/AiInsights`: Giám sát 3 mô hình ML.NET, phân tích cảm xúc đánh giá, Retrain và thử nghiệm trực tiếp.
  - `/Admin/Users`: Quản lý người dùng, thay đổi vai trò và trạng thái hoạt động (chỉ `Admin`).

---

## 7. Machine Learning (ML.NET — 100% C#)

Hệ thống tích hợp trực tiếp **Microsoft.ML (ML.NET)** trong `PetCareHub.Api` (không cần Python/service ngoài khi vận hành), chuẩn hóa tiếng Việt có dấu & không dấu (`NormalizeVietnamese`), chia tập train/test 80/20 để đánh giá chỉ số thực và lưu mô hình `.zip` tại `PetCareHub.Api/MLModels/`.

### 3 mô hình ML.NET được huấn luyện
1. **Chat Intent Classifier (`chat_intent_model.zip`)**
   - **Thuật toán:** `SdcaMaximumEntropy` + `FeaturizeText`
   - **Nhiệm vụ:** Phân loại câu hỏi tiếng Việt vào 8 ý định (`greeting`, `price_inquiry`, `grooming_spa`, `vet_health`, `vaccination`, `pet_hotel`, `booking_slots`, `staff_info`) và kết hợp dữ liệu DB thực (giá dịch vụ, khung giờ trống hôm nay/ngày mai, danh sách bác sĩ) để trả lời kèm dịch vụ & nút hành động.
2. **Smart Service Recommender (`service_recommender_model.zip`)**
   - **Thuật toán:** `SdcaMaximumEntropy` + `OneHotEncoding(Species)` + `WeightKg` + `AgeMonths` + `FeaturizeText(NormalizedNotes)`
   - **Nhiệm vụ:** Dự đoán nhóm dịch vụ phù hợp nhất trong 5 danh mục (`tam-grooming`, `kham-dieu-tri-thu-y`, `tiem-phong-xet-nghiem`, `khach-san-thu-cung`, `spa-huan-luyen`), kết hợp dữ liệu thú cưng/lịch hẹn trong DB khi huấn luyện lại.
3. **Review Sentiment Analyzer (`review_sentiment_model.zip`)**
   - **Thuật toán:** `SdcaLogisticRegression` + `FeaturizeText`
   - **Nhiệm vụ:** Phân loại cảm xúc đánh giá khách hàng (`Tích cực` / `Tiêu cực`) kèm xác suất, tự động bổ sung dữ liệu từ bảng `Reviews` trong SQL Server.

### API Endpoints (`/api/ml`)
- `POST /api/ml/chat` (`[AllowAnonymous]`): ChatBox AI trả về `reply`, `detectedIntent`, `intentLabel`, `confidence`, `suggestedServices`, `quickActions`.
- `POST /api/ml/recommend-services` (`[AllowAnonymous]`): Gợi ý Top dịch vụ theo `petId` hoặc thông số `species`, `weightKg`, `ageMonths`, `notes`.
- `POST /api/ml/predict-sentiment` (`[AllowAnonymous]`): Phân tích cảm xúc văn bản đánh giá (`isPositive`, `sentiment`, `probability`, `score`).
- `GET /api/ml/status` (`Admin`, `Staff`): Trả về thông tin engine, 3 bảng chỉ số mô hình (`Accuracy`, `MacroAccuracy`, `F1Score`, `trainingSamples`, `modelFile`) và thống kê cảm xúc các đánh giá trong DB.
- `POST /api/ml/retrain` (`Admin`, `Staff`): Huấn luyện lại cả 3 mô hình trên dữ liệu hiện tại trong SQL Server và cập nhật file `.zip`.

### Kịch bản demo nhanh khi chấm điểm
1. **ChatBox AI mọi trang:** Bấm nút **"Trợ lý AI"** ở góc dưới bên phải → chọn chip `"Chó bị ngứa da"` hoặc `"Còn giờ trống không?"` → xem ý định nhận diện, độ tin cậy (%) và bấm thẳng vào dịch vụ gợi ý.
2. **Gợi ý dịch vụ khi Đặt lịch:** Đăng nhập Customer (`khachhang@petcarehub.vn`), vào `/Bookings/Create` → nhập nhu cầu vào hộp **Gợi ý dịch vụ bằng AI (ML.NET)** → bấm **Gợi ý dịch vụ phù hợp** → bấm **Chọn ngay** để tự động tích dịch vụ và cập nhật tổng tiền.
3. **Gợi ý theo hồ sơ thú cưng:** Vào `/Pets/Details/1` → xem khối **Gợi ý chăm sóc AI (ML.NET)** cho bé.
4. **Admin AI Insights & Retrain:** Đăng nhập Admin (`admin@petcarehub.vn`) → vào `/Admin/AiInsights` → xem chỉ số 3 mô hình, bảng phân tích cảm xúc review từ DB, thử nghiệm Live Playground, và bấm **Huấn luyện lại mô hình (Retrain)**.

---

## 8. Build & Kiểm tra nhanh

```powershell
# Build toàn bộ solution (.NET 10)
dotnet build .\PetCareHub.slnx

# Khởi chạy đồng thời API (5201) & App_Web (5202)
.\run-all.ps1
```
