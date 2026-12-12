-- ============================================================================
-- PetCare Hub - Database Schema & Seed Data Script (UTF-8)
-- SQL Server 2022 / Express (Idempotent)
-- Default password for all seeded users: Password123!
-- ============================================================================

IF DB_ID(N'dbPetCareHub') IS NULL
BEGIN
    CREATE DATABASE [dbPetCareHub];
END
GO

USE [dbPetCareHub];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- 1. TABLES
-- ============================================================================

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        FullName        NVARCHAR(100)     NOT NULL,
        Email           NVARCHAR(150)     NOT NULL,
        Phone           NVARCHAR(20)      NULL,
        PasswordHash    NVARCHAR(255)     NOT NULL,
        Role            NVARCHAR(20)      NOT NULL CONSTRAINT DF_Users_Role DEFAULT (N'Customer'),
        AvatarUrl       NVARCHAR(500)     NULL,
        Specialization  NVARCHAR(200)     NULL,
        IsActive        BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        CreatedAt       DATETIME2         NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (GETUTCDATE())
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Email' AND object_id = OBJECT_ID(N'dbo.Users'))
BEGIN
    CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email);
END
GO

IF OBJECT_ID(N'dbo.ServiceCategories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ServiceCategories (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ServiceCategories PRIMARY KEY,
        Name          NVARCHAR(100)     NOT NULL,
        Slug          NVARCHAR(100)     NOT NULL,
        Description   NVARCHAR(500)     NULL,
        IconName      NVARCHAR(50)      NULL,
        DisplayOrder  INT               NOT NULL CONSTRAINT DF_ServiceCategories_DisplayOrder DEFAULT (0),
        IsActive      BIT               NOT NULL CONSTRAINT DF_ServiceCategories_IsActive DEFAULT (1)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ServiceCategories_Slug' AND object_id = OBJECT_ID(N'dbo.ServiceCategories'))
BEGIN
    CREATE UNIQUE INDEX IX_ServiceCategories_Slug ON dbo.ServiceCategories(Slug);
END
GO

IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Services (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Services PRIMARY KEY,
        CategoryId       INT               NOT NULL,
        Name             NVARCHAR(150)     NOT NULL,
        Description      NVARCHAR(1000)    NULL,
        Price            DECIMAL(18,0)     NOT NULL,
        DurationMinutes  INT               NOT NULL,
        PetTypeTarget    NVARCHAR(20)      NOT NULL CONSTRAINT DF_Services_PetTypeTarget DEFAULT (N'All'),
        ImageUrl         NVARCHAR(500)     NULL,
        IsFeatured       BIT               NOT NULL CONSTRAINT DF_Services_IsFeatured DEFAULT (0),
        IsActive         BIT               NOT NULL CONSTRAINT DF_Services_IsActive DEFAULT (1),
        CreatedAt        DATETIME2         NOT NULL CONSTRAINT DF_Services_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_Services_ServiceCategories_CategoryId
            FOREIGN KEY (CategoryId) REFERENCES dbo.ServiceCategories(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Services_CategoryId' AND object_id = OBJECT_ID(N'dbo.Services'))
BEGIN
    CREATE INDEX IX_Services_CategoryId ON dbo.Services(CategoryId);
END
GO

IF OBJECT_ID(N'dbo.Pets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Pets (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pets PRIMARY KEY,
        OwnerId       INT               NOT NULL,
        Name          NVARCHAR(100)     NOT NULL,
        Species       NVARCHAR(50)      NOT NULL,
        Breed         NVARCHAR(100)     NULL,
        Gender        NVARCHAR(20)      NULL,
        BirthDate     DATE              NULL,
        WeightKg      DECIMAL(5,2)      NULL,
        Color         NVARCHAR(50)      NULL,
        MedicalNotes  NVARCHAR(1000)    NULL,
        AvatarUrl     NVARCHAR(500)     NULL,
        IsActive      BIT               NOT NULL CONSTRAINT DF_Pets_IsActive DEFAULT (1),
        CreatedAt     DATETIME2         NOT NULL CONSTRAINT DF_Pets_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_Pets_Users_OwnerId
            FOREIGN KEY (OwnerId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Pets_OwnerId' AND object_id = OBJECT_ID(N'dbo.Pets'))
BEGIN
    CREATE INDEX IX_Pets_OwnerId ON dbo.Pets(OwnerId);
END
GO

IF OBJECT_ID(N'dbo.Appointments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Appointments (
        Id                    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Appointments PRIMARY KEY,
        BookingCode           NVARCHAR(30)      NOT NULL,
        CustomerId            INT               NOT NULL,
        PetId                 INT               NOT NULL,
        StaffId               INT               NULL,
        AppointmentDate       DATE              NOT NULL,
        TimeSlot              NVARCHAR(10)      NOT NULL,
        TotalDurationMinutes  INT               NOT NULL,
        TotalPrice            DECIMAL(18,0)     NOT NULL,
        Status                NVARCHAR(20)      NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT (N'Pending'),
        CustomerNotes         NVARCHAR(500)     NULL,
        StaffNotes            NVARCHAR(500)     NULL,
        CreatedAt             DATETIME2         NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt             DATETIME2         NOT NULL CONSTRAINT DF_Appointments_UpdatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_Appointments_Users_CustomerId
            FOREIGN KEY (CustomerId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_Appointments_Pets_PetId
            FOREIGN KEY (PetId) REFERENCES dbo.Pets(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_Appointments_Users_StaffId
            FOREIGN KEY (StaffId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_BookingCode' AND object_id = OBJECT_ID(N'dbo.Appointments'))
BEGIN
    CREATE UNIQUE INDEX IX_Appointments_BookingCode ON dbo.Appointments(BookingCode);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Appointments_AppointmentDate_TimeSlot' AND object_id = OBJECT_ID(N'dbo.Appointments'))
BEGIN
    CREATE INDEX IX_Appointments_AppointmentDate_TimeSlot ON dbo.Appointments(AppointmentDate, TimeSlot);
END
GO

IF OBJECT_ID(N'dbo.AppointmentItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppointmentItems (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AppointmentItems PRIMARY KEY,
        AppointmentId    INT               NOT NULL,
        ServiceId        INT               NOT NULL,
        Quantity         INT               NOT NULL CONSTRAINT DF_AppointmentItems_Quantity DEFAULT (1),
        UnitPrice        DECIMAL(18,0)     NOT NULL,
        DurationMinutes  INT               NOT NULL,
        CONSTRAINT FK_AppointmentItems_Appointments_AppointmentId
            FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(Id) ON DELETE CASCADE,
        CONSTRAINT FK_AppointmentItems_Services_ServiceId
            FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AppointmentItems_AppointmentId' AND object_id = OBJECT_ID(N'dbo.AppointmentItems'))
BEGIN
    CREATE INDEX IX_AppointmentItems_AppointmentId ON dbo.AppointmentItems(AppointmentId);
END
GO

IF OBJECT_ID(N'dbo.HealthRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HealthRecords (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HealthRecords PRIMARY KEY,
        PetId          INT               NOT NULL,
        AppointmentId  INT               NULL,
        StaffId        INT               NULL,
        RecordType     NVARCHAR(30)      NOT NULL,
        Title          NVARCHAR(200)     NOT NULL,
        Diagnosis      NVARCHAR(1000)    NULL,
        Treatment      NVARCHAR(1000)    NULL,
        WeightKg       DECIMAL(5,2)      NULL,
        NextDueDate    DATE              NULL,
        RecordedAt     DATETIME2         NOT NULL CONSTRAINT DF_HealthRecords_RecordedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_HealthRecords_Pets_PetId
            FOREIGN KEY (PetId) REFERENCES dbo.Pets(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_HealthRecords_Appointments_AppointmentId
            FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_HealthRecords_Users_StaffId
            FOREIGN KEY (StaffId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HealthRecords_PetId' AND object_id = OBJECT_ID(N'dbo.HealthRecords'))
BEGIN
    CREATE INDEX IX_HealthRecords_PetId ON dbo.HealthRecords(PetId);
END
GO

IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Reviews (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY,
        AppointmentId  INT               NOT NULL,
        CustomerId     INT               NOT NULL,
        ServiceId      INT               NOT NULL,
        Rating         INT               NOT NULL,
        Comment        NVARCHAR(1000)    NULL,
        CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_Reviews_Appointments_AppointmentId
            FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_Reviews_Users_CustomerId
            FOREIGN KEY (CustomerId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_Reviews_Services_ServiceId
            FOREIGN KEY (ServiceId) REFERENCES dbo.Services(Id) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Reviews_AppointmentId' AND object_id = OBJECT_ID(N'dbo.Reviews'))
BEGIN
    CREATE UNIQUE INDEX IX_Reviews_AppointmentId ON dbo.Reviews(AppointmentId);
END
GO

-- ---------------------------------------------------------------------------
-- Module Khách sạn thú cưng: PetRooms, Boardings
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.PetRooms', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PetRooms (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PetRooms PRIMARY KEY,
        Code           NVARCHAR(20)      NOT NULL,
        Name           NVARCHAR(100)     NOT NULL,
        RoomType       NVARCHAR(20)      NOT NULL,   -- Chó nhỏ | Chó lớn | Mèo
        PricePerNight  DECIMAL(18,0)     NOT NULL,
        Description    NVARCHAR(500)     NULL,
        ImageUrl       NVARCHAR(500)     NULL,
        Status         NVARCHAR(20)      NOT NULL CONSTRAINT DF_PetRooms_Status DEFAULT (N'Available'), -- Available | Maintenance
        IsActive       BIT               NOT NULL CONSTRAINT DF_PetRooms_IsActive DEFAULT (1),
        CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_PetRooms_CreatedAt DEFAULT (GETUTCDATE())
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PetRooms_Code' AND object_id = OBJECT_ID(N'dbo.PetRooms'))
BEGIN
    CREATE UNIQUE INDEX IX_PetRooms_Code ON dbo.PetRooms(Code);
END
GO

IF OBJECT_ID(N'dbo.Boardings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Boardings (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Boardings PRIMARY KEY,
        BoardingCode      NVARCHAR(20)      NOT NULL,
        CustomerId        INT               NOT NULL CONSTRAINT FK_Boardings_Users_CustomerId REFERENCES dbo.Users(Id),
        PetId             INT               NOT NULL CONSTRAINT FK_Boardings_Pets_PetId REFERENCES dbo.Pets(Id),
        RoomId            INT               NOT NULL CONSTRAINT FK_Boardings_PetRooms_RoomId REFERENCES dbo.PetRooms(Id),
        CheckInDate       DATE              NOT NULL,
        CheckOutDate      DATE              NOT NULL,
        Nights            INT               NOT NULL,
        PricePerNight     DECIMAL(18,0)     NOT NULL,
        TotalPrice        DECIMAL(18,0)     NOT NULL,
        Status            NVARCHAR(20)      NOT NULL CONSTRAINT DF_Boardings_Status DEFAULT (N'Pending'), -- Pending | Confirmed | CheckedIn | CheckedOut | Cancelled
        CustomerNotes     NVARCHAR(500)     NULL,
        StaffNotes        NVARCHAR(500)     NULL,
        ActualCheckInAt   DATETIME2         NULL,
        ActualCheckOutAt  DATETIME2         NULL,
        CreatedAt         DATETIME2         NOT NULL CONSTRAINT DF_Boardings_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt         DATETIME2         NOT NULL CONSTRAINT DF_Boardings_UpdatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT CK_Boardings_Dates CHECK (CheckOutDate > CheckInDate)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Boardings_BoardingCode' AND object_id = OBJECT_ID(N'dbo.Boardings'))
BEGIN
    CREATE UNIQUE INDEX IX_Boardings_BoardingCode ON dbo.Boardings(BoardingCode);
    CREATE INDEX IX_Boardings_RoomId_CheckInDate_CheckOutDate ON dbo.Boardings(RoomId, CheckInDate, CheckOutDate);
    CREATE INDEX IX_Boardings_CustomerId ON dbo.Boardings(CustomerId);
    CREATE INDEX IX_Boardings_PetId ON dbo.Boardings(PetId);
END
GO

-- ---------------------------------------------------------------------------
-- Module Thanh toán / Hóa đơn: Invoices
-- Mỗi hóa đơn gắn đúng 1 nguồn: lịch hẹn (AppointmentId) hoặc lượt lưu trú (BoardingId)
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Invoices (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
        InvoiceCode         NVARCHAR(20)      NOT NULL,   -- HD-YYYYMMDD-XXX theo ngày tạo
        CustomerId          INT               NOT NULL CONSTRAINT FK_Invoices_Users_CustomerId REFERENCES dbo.Users(Id),
        AppointmentId       INT               NULL     CONSTRAINT FK_Invoices_Appointments_AppointmentId REFERENCES dbo.Appointments(Id),
        BoardingId          INT               NULL     CONSTRAINT FK_Invoices_Boardings_BoardingId REFERENCES dbo.Boardings(Id),
        TotalAmount         DECIMAL(18,0)     NOT NULL,
        Status              NVARCHAR(20)      NOT NULL CONSTRAINT DF_Invoices_Status DEFAULT (N'Unpaid'), -- Unpaid | Paid | Cancelled
        PaymentMethod       NVARCHAR(20)      NULL,       -- Cash | Transfer
        PaidAt              DATETIME2         NULL,
        CollectedByStaffId  INT               NULL     CONSTRAINT FK_Invoices_Users_CollectedByStaffId REFERENCES dbo.Users(Id),
        Notes               NVARCHAR(500)     NULL,
        CreatedAt           DATETIME2         NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt           DATETIME2         NOT NULL CONSTRAINT DF_Invoices_UpdatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT CK_Invoices_Source CHECK ((AppointmentId IS NOT NULL AND BoardingId IS NULL) OR (AppointmentId IS NULL AND BoardingId IS NOT NULL)),
        CONSTRAINT CK_Invoices_Status CHECK (Status IN (N'Unpaid', N'Paid', N'Cancelled')),
        CONSTRAINT CK_Invoices_PaymentMethod CHECK (PaymentMethod IS NULL OR PaymentMethod IN (N'Cash', N'Transfer'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Invoices_InvoiceCode' AND object_id = OBJECT_ID(N'dbo.Invoices'))
BEGIN
    CREATE UNIQUE INDEX IX_Invoices_InvoiceCode ON dbo.Invoices(InvoiceCode);
    CREATE UNIQUE INDEX IX_Invoices_AppointmentId ON dbo.Invoices(AppointmentId) WHERE AppointmentId IS NOT NULL;
    CREATE UNIQUE INDEX IX_Invoices_BoardingId ON dbo.Invoices(BoardingId) WHERE BoardingId IS NOT NULL;
    CREATE INDEX IX_Invoices_CustomerId ON dbo.Invoices(CustomerId);
    CREATE INDEX IX_Invoices_CollectedByStaffId ON dbo.Invoices(CollectedByStaffId);
END
GO

-- ============================================================================
-- 2. SEED DATA (Idempotent)
-- ============================================================================

DECLARE @PasswordHash NVARCHAR(255) = N'$2a$11$qLJJd6xo0IZANIjKfxbuhurEX1EFFAjhzxars43kbTMwMPIj58X2W'; -- Password123!
DECLARE @Now DATETIME2 = GETUTCDATE();
DECLARE @Today DATE = CAST(GETDATE() AS DATE);

IF NOT EXISTS (SELECT 1 FROM dbo.Users)
BEGIN
    SET IDENTITY_INSERT dbo.Users ON;
    INSERT INTO dbo.Users (Id, FullName, Email, Phone, PasswordHash, Role, AvatarUrl, Specialization, IsActive, CreatedAt) VALUES
    (1, N'Đặng Thái Nguyên',     N'admin@petcarehub.vn',    N'0901000001', @PasswordHash, N'Admin',    N'/images/logo.svg',             N'Quản trị hệ thống PetCare Hub',                 1, DATEADD(DAY, -60, @Now)),
    (2, N'BS. Trần Đình Nguyên', N'bs.minh@petcarehub.vn',  N'0901000002', @PasswordHash, N'Staff',    N'/images/staff-vet-1.jpg',      N'Bác sĩ thú y - Nội khoa & Tiêm phòng',          1, DATEADD(DAY, -55, @Now)),
    (3, N'Lê Thị Ngọc Lan',      N'spa.lan@petcarehub.vn',  N'0901000003', @PasswordHash, N'Staff',    N'/images/staff-groomer.jpg',    N'Chuyên viên Grooming & Spa',                    1, DATEADD(DAY, -50, @Now)),
    (4, N'BS. Phạm Gia Hùng',    N'bs.hung@petcarehub.vn',  N'0901000004', @PasswordHash, N'Staff',    N'/images/staff-vet-2.jpg',      N'Bác sĩ thú y - Ngoại khoa & Dinh dưỡng',        1, DATEADD(DAY, -45, @Now)),
    (5, N'Đặng Thái Nguyên',     N'khachhang@petcarehub.vn',N'0909123456', @PasswordHash, N'Customer', N'/images/pet-corgi.jpg',        NULL,                                             1, DATEADD(DAY, -30, @Now)),
    (6, N'Trần Đình Nguyên',     N'hoa.nguyen@petcarehub.vn',N'0909654321',@PasswordHash, N'Customer', N'/images/pet-poodle.jpg',       NULL,                                             1, DATEADD(DAY, -25, @Now));
    SET IDENTITY_INSERT dbo.Users OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.ServiceCategories)
BEGIN
    SET IDENTITY_INSERT dbo.ServiceCategories ON;
    INSERT INTO dbo.ServiceCategories (Id, Name, Slug, Description, IconName, DisplayOrder, IsActive) VALUES
    (1, N'Tắm & Grooming',          N'tam-grooming',          N'Tắm sạch, vệ sinh tai móng và cắt tỉa tạo kiểu chuyên nghiệp cho thú cưng.',                        N'scissors',    1, 1),
    (2, N'Khám & Điều trị Thú y',   N'kham-dieu-tri-thu-y',   N'Khám tổng quát, chẩn đoán hình ảnh, điều trị nội ngoại khoa bởi bác sĩ thú y giàu kinh nghiệm.',  N'stethoscope', 2, 1),
    (3, N'Tiêm phòng & Xét nghiệm', N'tiem-phong-xet-nghiem', N'Tiêm phòng vaccine định kỳ, tẩy giun và xét nghiệm máu chuyên sâu.',                              N'syringe',     3, 1),
    (4, N'Khách sạn Thú cưng',      N'khach-san-thu-cung',      N'Phòng lưu trú sạch sẽ, điều hòa 24/7, camera theo dõi và chế độ ăn riêng biệt.',                  N'home',        4, 1),
    (5, N'Spa & Huấn luyện',        N'spa-huan-luyen',        N'Thư giãn spa thảo dược, massage phục hồi và huấn luyện kỹ năng cơ bản.',                           N'sparkles',    5, 1);
    SET IDENTITY_INSERT dbo.ServiceCategories OFF;
END
GO

DECLARE @NowSvc DATETIME2 = GETUTCDATE();
IF NOT EXISTS (SELECT 1 FROM dbo.Services)
BEGIN
    SET IDENTITY_INSERT dbo.Services ON;
    INSERT INTO dbo.Services (Id, CategoryId, Name, Description, Price, DurationMinutes, PetTypeTarget, ImageUrl, IsFeatured, IsActive, CreatedAt) VALUES
    (1,  1, N'Tắm gội thảo dược & Vệ sinh cơ bản',           N'Tắm sữa tắm thảo dược dịu nhẹ, sấy khô tạo phồng, vệ sinh tai, cắt dũa móng và vắt tuyến hôi.',         180000, 45,  N'All', N'/images/service-grooming.jpg', 1, 1, DATEADD(DAY, -40, @NowSvc)),
    (2,  1, N'Cắt tỉa lông tạo kiểu Salon',                   N'Tư vấn dáng lông phù hợp giống chó (Poodle, Corgi, Pomeranian), cắt tỉa tạo kiểu thẩm mỹ chuẩn salon.',   350000, 90,  N'Dog', N'/images/service-grooming.jpg', 1, 1, DATEADD(DAY, -40, @NowSvc)),
    (3,  1, N'Gói Grooming toàn diện cho Mèo',                N'Tắm gội khử dầu thừa, chải rụng lông tơ, vệ sinh tai mắt và cắt móng nhẹ nhàng không gây stress.',        320000, 75,  N'Cat', N'/images/service-grooming.jpg', 0, 1, DATEADD(DAY, -39, @NowSvc)),
    (4,  2, N'Khám sức khỏe tổng quát định kỳ',               N'Kiểm tra tim phổi, răng miệng, da lông, nhiệt độ, cân nặng và tư vấn dinh dưỡng toàn diện.',              200000, 40,  N'All', N'/images/service-vet.jpg',      1, 1, DATEADD(DAY, -38, @NowSvc)),
    (5,  2, N'Siêu âm & Chẩn đoán hình ảnh',                  N'Siêu âm ổ bụng, kiểm tra thai kỳ hoặc phát hiện sớm các vấn đề nội tạng với máy chuyên dụng.',            450000, 60,  N'All', N'/images/service-vet.jpg',      0, 1, DATEADD(DAY, -37, @NowSvc)),
    (6,  2, N'Cạo vôi răng & Chăm sóc nha khoa',              N'Làm sạch mảng bám cao răng bằng sóng siêu âm, đánh bóng men răng và khử mùi hôi miệng.',                  650000, 90,  N'All', N'/images/service-vet.jpg',      0, 1, DATEADD(DAY, -36, @NowSvc)),
    (7,  3, N'Tiêm vaccine 7 bệnh cho Chó',                   N'Vaccine nhập khẩu chính hãng phòng Care, Parvo, Viêm gan, Phó cúm, Lepto kèm sổ theo dõi điện tử.',       280000, 30,  N'Dog', N'/images/service-vaccine.jpg',  1, 1, DATEADD(DAY, -35, @NowSvc)),
    (8,  3, N'Tiêm vaccine 4 bệnh cho Mèo',                   N'Phòng bệnh giảm bạch cầu, viêm mũi khí quản truyền nhiễm, Calici và Chlamydia cho mèo.',                  260000, 30,  N'Cat', N'/images/service-vaccine.jpg',  0, 1, DATEADD(DAY, -34, @NowSvc)),
    (9,  3, N'Tẩy giun & Phòng ký sinh trùng',                N'Tẩy nội ký sinh trùng và nhỏ gáy phòng ve rận, bọ chét an toàn theo cân nặng thú cưng.',                  120000, 30,  N'All', N'/images/service-vaccine.jpg',  0, 1, DATEADD(DAY, -33, @NowSvc)),
    (10, 4, N'Phòng VIP Khách sạn Thú cưng (1 ngày)',         N'Phòng riêng khử khuẩn UV, điều hòa mát mẻ, 2 bữa dinh dưỡng và 2 lần dạo chơi cùng nhân viên.',           400000, 120, N'All', N'/images/service-hotel.jpg',    1, 1, DATEADD(DAY, -32, @NowSvc)),
    (11, 4, N'Trông giữ ban ngày & Vui chơi (Daycare)',       N'Không gian vận động có giám sát dành cho thú cưng trong ngày khi chủ bận công tác.',                      220000, 120, N'All', N'/images/service-hotel.jpg',    0, 1, DATEADD(DAY, -31, @NowSvc)),
    (12, 5, N'Liệu trình Spa bùn khoáng & Massage thư giãn',  N'Ủ bùn khoáng biển chết dưỡng ẩm da lông, ngâm bồn sục ozone và massage giảm căng thẳng cơ khớp.',         850000, 120, N'All', N'/images/service-spa.jpg',      1, 1, DATEADD(DAY, -30, @NowSvc));
    SET IDENTITY_INSERT dbo.Services OFF;
END
GO

DECLARE @NowPet DATETIME2 = GETUTCDATE();
IF NOT EXISTS (SELECT 1 FROM dbo.Pets)
BEGIN
    SET IDENTITY_INSERT dbo.Pets ON;
    INSERT INTO dbo.Pets (Id, OwnerId, Name, Species, Breed, Gender, BirthDate, WeightKg, Color, MedicalNotes, AvatarUrl, IsActive, CreatedAt) VALUES
    (1, 5, N'Milo',   N'Chó', N'Corgi Pembroke',           N'Đực', '2024-03-15', 11.50, N'Vàng trắng', N'Nhạy cảm với xà phòng hương liệu mạnh, thích bánh thưởng vị cá hồi.', N'/images/pet-corgi.jpg',    1, DATEADD(DAY, -28, @NowPet)),
    (2, 5, N'Bông',   N'Mèo', N'Mèo Anh lông ngắn (ALN)',  N'Cái', '2024-08-20', 4.20,  N'Xám xanh',   N'Hơi nhát người lạ, cần giữ nhẹ nhàng khi cắt móng.',                  N'/images/pet-aln.jpg',      1, DATEADD(DAY, -26, @NowPet)),
    (3, 5, N'Lucky',  N'Chó', N'Golden Retriever',         N'Đực', '2023-05-10', 26.80, N'Vàng kem',   N'Khỏe mạnh, thân thiện, đã tiêm đầy đủ các mũi cơ bản.',               N'/images/pet-golden.jpg',   1, DATEADD(DAY, -25, @NowPet)),
    (4, 5, N'Mochi',  N'Mèo', N'Munchkin',                 N'Cái', '2025-01-12', 3.10,  N'Tam thể',    N'Cần theo dõi lịch tẩy giun định kỳ 3 tháng/lần.',                      N'/images/pet-munchkin.jpg', 1, DATEADD(DAY, -22, @NowPet)),
    (5, 6, N'Cà Phê', N'Chó', N'Poodle Toy',               N'Đực', '2024-06-05', 4.80,  N'Nâu đỏ',     N'Lông xoăn dày, cần chải kỹ trước khi tắm.',                           N'/images/pet-poodle.jpg',   1, DATEADD(DAY, -20, @NowPet)),
    (6, 6, N'Nắng',   N'Mèo', N'Ragdoll',                  N'Cái', '2024-11-01', 4.50,  N'Trắng kem',  N'Dị ứng nhẹ với thức ăn hải sản.',                                     N'/images/pet-ragdoll.jpg',  1, DATEADD(DAY, -18, @NowPet));
    SET IDENTITY_INSERT dbo.Pets OFF;
END
GO

DECLARE @NowAppt DATETIME2 = GETUTCDATE();
DECLARE @TodayAppt DATE = CAST(GETDATE() AS DATE);
IF NOT EXISTS (SELECT 1 FROM dbo.Appointments)
BEGIN
    SET IDENTITY_INSERT dbo.Appointments ON;
    INSERT INTO dbo.Appointments (Id, BookingCode, CustomerId, PetId, StaffId, AppointmentDate, TimeSlot, TotalDurationMinutes, TotalPrice, Status, CustomerNotes, StaffNotes, CreatedAt, UpdatedAt) VALUES
    (1, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -5, @TodayAppt), 112) + N'-001', 5, 1, 3,    DATEADD(DAY, -5, @TodayAppt), N'09:30', 135, 530000, N'Completed',  N'Tỉa gọn lông vùng chân và mông cho Milo.',       N'Bé ngoan, hợp tác tốt. Đã dùng sữa tắm dịu nhẹ.',         DATEADD(DAY, -7, @NowAppt), DATEADD(DAY, -5, @NowAppt)),
    (2, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -4, @TodayAppt), 112) + N'-002', 5, 2, 2,    DATEADD(DAY, -4, @TodayAppt), N'10:30', 70,  460000, N'Completed',  N'Khám định kỳ và tiêm nhắc lại vaccine cho Bông.',N'Nhiệt độ 38.5°C bình thường, đã tiêm mũi nhắc 4 bệnh.',   DATEADD(DAY, -6, @NowAppt), DATEADD(DAY, -4, @NowAppt)),
    (3, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -3, @TodayAppt), 112) + N'-003', 6, 5, 3,    DATEADD(DAY, -3, @TodayAppt), N'14:30', 120, 850000, N'Completed',  N'Thử liệu trình spa bùn khoáng dưỡng lông.',      N'Lông mượt rõ rệt sau ủ khoáng và massage.',               DATEADD(DAY, -5, @NowAppt), DATEADD(DAY, -3, @NowAppt)),
    (4, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -2, @TodayAppt), 112) + N'-004', 5, 3, 4,    DATEADD(DAY, -2, @TodayAppt), N'15:30', 90,  650000, N'Completed',  N'Kiểm tra cao răng cho Lucky.',                   N'Đã cạo vôi răng siêu âm và đánh bóng sạch sẽ.',          DATEADD(DAY, -4, @NowAppt), DATEADD(DAY, -2, @NowAppt)),
    (5, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -1, @TodayAppt), 112) + N'-005', 6, 6, 2,    DATEADD(DAY, -1, @TodayAppt), N'08:30', 105, 440000, N'Completed',  N'Tắm grooming và tẩy giun định kỳ cho Nắng.',     N'Hoàn tất grooming nhẹ nhàng, đã cho uống thuốc tẩy giun.',DATEADD(DAY, -3, @NowAppt), DATEADD(DAY, -1, @NowAppt)),
    (6, N'PC-' + CONVERT(NVARCHAR(8), @TodayAppt, 112)                   + N'-006', 5, 1, 2,    @TodayAppt,                   N'09:30', 30,  280000, N'InProgress', N'Tiêm nhắc vaccine 7 bệnh cho Milo.',             N'Đang theo dõi sau tiêm tại phòng khám.',                  DATEADD(DAY, -2, @NowAppt), @NowAppt),
    (7, N'PC-' + CONVERT(NVARCHAR(8), @TodayAppt, 112)                   + N'-007', 6, 5, 3,    @TodayAppt,                   N'14:30', 90,  350000, N'Confirmed',  N'Tỉa dáng Teddy Bear cho Cà Phê.',                N'Đã xếp lịch chuyên viên Lan.',                           DATEADD(DAY, -1, @NowAppt), @NowAppt),
    (8, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, 2, @TodayAppt), 112)  + N'-008', 5, 4, NULL, DATEADD(DAY, 2, @TodayAppt),  N'10:30', 70,  320000, N'Pending',    N'Khám tổng quát và tẩy giun cho Mochi.',          NULL,                                                       @NowAppt,                   @NowAppt),
    (9, N'PC-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -2, @TodayAppt), 112) + N'-009', 5, 2, 3,    DATEADD(DAY, -2, @TodayAppt), N'16:30', 120, 220000, N'Cancelled',  N'Gửi Daycare buổi chiều.',                        N'Khách hàng đổi lịch sang tuần sau.',                      DATEADD(DAY, -4, @NowAppt), DATEADD(DAY, -3, @NowAppt));
    SET IDENTITY_INSERT dbo.Appointments OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AppointmentItems)
BEGIN
    SET IDENTITY_INSERT dbo.AppointmentItems ON;
    INSERT INTO dbo.AppointmentItems (Id, AppointmentId, ServiceId, Quantity, UnitPrice, DurationMinutes) VALUES
    (1,  1, 1,  1, 180000, 45),
    (2,  1, 2,  1, 350000, 90),
    (3,  2, 4,  1, 200000, 40),
    (4,  2, 8,  1, 260000, 30),
    (5,  3, 12, 1, 850000, 120),
    (6,  4, 6,  1, 650000, 90),
    (7,  5, 3,  1, 320000, 75),
    (8,  5, 9,  1, 120000, 30),
    (9,  6, 7,  1, 280000, 30),
    (10, 7, 2,  1, 350000, 90),
    (11, 8, 4,  1, 200000, 40),
    (12, 8, 9,  1, 120000, 30),
    (13, 9, 11, 1, 220000, 120);
    SET IDENTITY_INSERT dbo.AppointmentItems OFF;
END
GO

DECLARE @NowHr DATETIME2 = GETUTCDATE();
DECLARE @TodayHr DATE = CAST(GETDATE() AS DATE);
IF NOT EXISTS (SELECT 1 FROM dbo.HealthRecords)
BEGIN
    SET IDENTITY_INSERT dbo.HealthRecords ON;
    INSERT INTO dbo.HealthRecords (Id, PetId, AppointmentId, StaffId, RecordType, Title, Diagnosis, Treatment, WeightKg, NextDueDate, RecordedAt) VALUES
    (1, 1, 1,    3, N'GroomingNote', N'Grooming & Cắt tỉa lông mùa đông',       N'Da sạch, không có ve rận hay nấm da.',                     N'Tắm thảo dược dịu nhẹ, tỉa gọn lông bàn chân và vùng bụng.',         11.50, DATEADD(DAY, 25, @TodayHr),  DATEADD(DAY, -5, @NowHr)),
    (2, 2, 2,    2, N'Vaccination',  N'Tiêm nhắc vaccine 4 bệnh FVRCP',          N'Sức khỏe ổn định, niêm mạc hồng hào, thân nhiệt 38.5°C.',   N'Tiêm 1 liều vaccine 4 bệnh cho mèo (lô VN-2026-08).',                 4.20,  DATEADD(DAY, 360, @TodayHr), DATEADD(DAY, -4, @NowHr)),
    (3, 5, 3,    3, N'GroomingNote', N'Spa bùn khoáng phục hồi lông xoăn',       N'Lông hơi khô phần đuôi, da khỏe.',                          N'Ủ khoáng dưỡng ẩm 20 phút, massage thư giãn.',                        4.80,  NULL,                        DATEADD(DAY, -3, @NowHr)),
    (4, 3, 4,    4, N'Checkup',      N'Cạo vôi răng & Kiểm tra nha khoa',        N'Cao răng độ 1 ở răng hàm trên, nướu không viêm.',          N'Cạo vôi siêu âm, đánh bóng men răng và hướng dẫn chải răng tại nhà.',26.80, DATEADD(DAY, 180, @TodayHr), DATEADD(DAY, -2, @NowHr)),
    (5, 6, 5,    2, N'Deworming',    N'Tẩy giun định kỳ quý IV',                 N'Tiêu hóa bình thường, phân khuôn đẹp.',                    N'Uống 1 viên Drontal Cat theo cân nặng 4.5kg.',                        4.50,  DATEADD(DAY, 14, @TodayHr),  DATEADD(DAY, -1, @NowHr)),
    (6, 4, NULL, 2, N'Vaccination',  N'Tiêm vaccine 4 bệnh mũi 1 cho Mochi',     N'Mèo con phát triển tốt, ăn uống bình thường.',             N'Đã tiêm mũi 1, hẹn tái chủng mũi 2.',                                 3.10,  DATEADD(DAY, 5, @TodayHr),   DATEADD(DAY, -16, @NowHr)),
    (7, 1, NULL, 4, N'Deworming',    N'Tẩy giun & Phòng ve rận',                 N'Không phát hiện ký sinh trùng ngoài da.',                   N'Nhỏ gáy phòng ve rận định kỳ.',                                       11.40, DATEADD(DAY, 9, @TodayHr),   DATEADD(DAY, -21, @NowHr)),
    (8, 3, NULL, 2, N'Checkup',      N'Khám dinh dưỡng & Xương khớp',            N'Khớp háng vận động linh hoạt, thể trạng cân đối.',          N'Duy trì bổ sung Omega-3 và glucosamine liều phòng ngừa.',             26.50, NULL,                        DATEADD(DAY, -35, @NowHr));
    SET IDENTITY_INSERT dbo.HealthRecords OFF;
END
GO

DECLARE @NowRev DATETIME2 = GETUTCDATE();
IF NOT EXISTS (SELECT 1 FROM dbo.Reviews)
BEGIN
    SET IDENTITY_INSERT dbo.Reviews ON;
    INSERT INTO dbo.Reviews (Id, AppointmentId, CustomerId, ServiceId, Rating, Comment, CreatedAt) VALUES
    (1, 1, 5, 2,  5, N'Chị Lan cắt tỉa cho Milo rất khéo, dáng tròn xinh mà bé không hề bị stress.',          DATEADD(DAY, -5, @NowRev)),
    (2, 2, 5, 4,  5, N'Bác sĩ Minh khám rất nhẹ nhàng và giải thích kỹ lịch tiêm tiếp theo cho Bông.',        DATEADD(DAY, -4, @NowRev)),
    (3, 3, 6, 12, 5, N'Gói spa bùn khoáng tuyệt vời! Bé Cà Phê về nhà lông mềm mịn và thơm rất dễ chịu.',    DATEADD(DAY, -3, @NowRev)),
    (4, 4, 5, 6,  4, N'Phòng khám sạch sẽ, bác sĩ Hùng làm răng nhanh và cẩn thận, hết hẳn mùi hôi miệng.',   DATEADD(DAY, -2, @NowRev)),
    (5, 5, 6, 3,  5, N'Nhân viên rất hiểu tâm lý mèo, bé Nắng vốn nhát nhưng vẫn hợp tác suốt buổi.',        DATEADD(DAY, -1, @NowRev));
    SET IDENTITY_INSERT dbo.Reviews OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PetRooms)
BEGIN
    INSERT INTO dbo.PetRooms (Code, Name, RoomType, PricePerNight, Description, ImageUrl, Status) VALUES
    (N'S01', N'Phòng Chó nhỏ Tiêu chuẩn 01', N'Chó nhỏ', 150000, N'Chuồng 80x60cm, đệm êm, camera theo dõi 24/7.',              N'/images/service-hotel.jpg', N'Available'),
    (N'S02', N'Phòng Chó nhỏ Tiêu chuẩn 02', N'Chó nhỏ', 150000, N'Chuồng 80x60cm, đệm êm, camera theo dõi 24/7.',              N'/images/service-hotel.jpg', N'Available'),
    (N'S03', N'Phòng Chó nhỏ VIP',           N'Chó nhỏ', 220000, N'Phòng riêng có điều hòa, dắt đi dạo 2 lần/ngày.',            N'/images/service-hotel.jpg', N'Available'),
    (N'L01', N'Phòng Chó lớn Tiêu chuẩn',    N'Chó lớn', 250000, N'Phòng 2x1.5m cho chó trên 10kg, sân chơi riêng.',            N'/images/service-hotel.jpg', N'Available'),
    (N'L02', N'Phòng Chó lớn VIP',           N'Chó lớn', 350000, N'Phòng rộng có điều hòa, tắm sấy khi trả phòng.',             N'/images/service-hotel.jpg', N'Available'),
    (N'C01', N'Phòng Mèo Tiêu chuẩn 01',     N'Mèo',     120000, N'Cat condo 3 tầng, khay cát riêng, khu yên tĩnh tách biệt chó.', N'/images/pet-cat.jpg',    N'Available'),
    (N'C02', N'Phòng Mèo Tiêu chuẩn 02',     N'Mèo',     120000, N'Cat condo 3 tầng, khay cát riêng, khu yên tĩnh tách biệt chó.', N'/images/pet-cat.jpg',    N'Available'),
    (N'C03', N'Phòng Mèo VIP',               N'Mèo',     180000, N'Phòng kính riêng, cây cào móng, đồ chơi tương tác.',          N'/images/pet-cat.jpg',       N'Maintenance');
END
GO

DECLARE @TodayBd DATE = CAST(GETDATE() AS DATE);
DECLARE @NowBd DATETIME2 = GETUTCDATE();
IF NOT EXISTS (SELECT 1 FROM dbo.Boardings)
BEGIN
    DECLARE @L01 INT = (SELECT Id FROM dbo.PetRooms WHERE Code = N'L01');
    DECLARE @L02 INT = (SELECT Id FROM dbo.PetRooms WHERE Code = N'L02');
    DECLARE @C01 INT = (SELECT Id FROM dbo.PetRooms WHERE Code = N'C01');

    INSERT INTO dbo.Boardings (BoardingCode, CustomerId, PetId, RoomId, CheckInDate, CheckOutDate, Nights, PricePerNight, TotalPrice, Status, ActualCheckInAt, ActualCheckOutAt, CreatedAt, UpdatedAt) VALUES
    (N'BD-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -6, @TodayBd), 112) + N'-001', 5, 1, @L01, DATEADD(DAY, -6, @TodayBd), DATEADD(DAY, -3, @TodayBd), 3, 250000, 750000, N'CheckedOut', DATEADD(DAY, -6, @NowBd), DATEADD(DAY, -3, @NowBd), DATEADD(DAY, -10, @NowBd), @NowBd),
    (N'BD-' + CONVERT(NVARCHAR(8), DATEADD(DAY, -1, @TodayBd), 112) + N'-001', 5, 2, @C01, DATEADD(DAY, -1, @TodayBd), DATEADD(DAY,  2, @TodayBd), 3, 120000, 360000, N'CheckedIn',  DATEADD(DAY, -1, @NowBd), NULL,                     DATEADD(DAY, -5, @NowBd),  @NowBd),
    (N'BD-' + CONVERT(NVARCHAR(8), DATEADD(DAY,  5, @TodayBd), 112) + N'-001', 5, 1, @L02, DATEADD(DAY,  5, @TodayBd), DATEADD(DAY,  7, @TodayBd), 2, 350000, 700000, N'Pending',    NULL,                     NULL,                     DATEADD(DAY, -1, @NowBd),  @NowBd);
END
GO

-- Hóa đơn cho các lịch hẹn Completed và lượt lưu trú CheckedOut đang có, xếp theo thời điểm hoàn thành.
-- Khoảng 1/3 nguồn gần nhất (tối thiểu 1) để Unpaid cho phần demo thu tiền, còn lại Paid (xen kẽ Cash/Transfer).
-- Mã HD-YYYYMMDD-XXX lấy theo ngày hoàn thành (giờ máy chủ), giống InvoiceSchemaInitializer của API.
DECLARE @UtcOffsetInv INT = DATEDIFF(MINUTE, GETUTCDATE(), GETDATE());
DECLARE @DefaultStaffInv INT = (SELECT TOP 1 Id FROM dbo.Users WHERE Role = N'Staff' AND IsActive = 1 ORDER BY Id);
IF NOT EXISTS (SELECT 1 FROM dbo.Invoices)
BEGIN
    ;WITH Sources AS (
        SELECT a.CustomerId, a.Id AS AppointmentId, CAST(NULL AS INT) AS BoardingId, a.TotalPrice, a.UpdatedAt AS DoneAt, a.StaffId
        FROM dbo.Appointments a
        WHERE a.Status = N'Completed'
        UNION ALL
        SELECT b.CustomerId, NULL, b.Id, b.TotalPrice, COALESCE(b.ActualCheckOutAt, b.UpdatedAt), NULL
        FROM dbo.Boardings b
        WHERE b.Status = N'CheckedOut'
    ),
    Ranked AS (
        SELECT s.*,
               CAST(DATEADD(MINUTE, @UtcOffsetInv, s.DoneAt) AS DATE) AS CodeDate,
               ROW_NUMBER() OVER (ORDER BY s.DoneAt DESC, ISNULL(s.AppointmentId, 0) DESC, ISNULL(s.BoardingId, 0) DESC) AS RecentRank,
               COUNT(*) OVER () AS TotalSources
        FROM Sources s
    ),
    Numbered AS (
        SELECT r.*,
               ROW_NUMBER() OVER (PARTITION BY r.CodeDate ORDER BY r.DoneAt, ISNULL(r.AppointmentId, 0), ISNULL(r.BoardingId, 0)) AS DaySeq,
               CASE WHEN r.RecentRank > CASE WHEN r.TotalSources / 3 < 1 THEN 1 ELSE r.TotalSources / 3 END THEN 1 ELSE 0 END AS IsPaid
        FROM Ranked r
    )
    INSERT INTO dbo.Invoices (InvoiceCode, CustomerId, AppointmentId, BoardingId, TotalAmount, Status, PaymentMethod, PaidAt, CollectedByStaffId, Notes, CreatedAt, UpdatedAt)
    SELECT N'HD-' + CONVERT(NVARCHAR(8), n.CodeDate, 112) + N'-' + RIGHT(N'00' + CAST(n.DaySeq AS NVARCHAR(3)), 3),
           n.CustomerId,
           n.AppointmentId,
           n.BoardingId,
           n.TotalPrice,
           CASE WHEN n.IsPaid = 1 THEN N'Paid' ELSE N'Unpaid' END,
           CASE WHEN n.IsPaid = 1 THEN CASE WHEN n.RecentRank % 2 = 0 THEN N'Cash' ELSE N'Transfer' END END,
           CASE WHEN n.IsPaid = 1 THEN DATEADD(MINUTE, 15, n.DoneAt) END,
           CASE WHEN n.IsPaid = 1 THEN COALESCE(n.StaffId, @DefaultStaffInv) END,
           NULL,
           n.DoneAt,
           CASE WHEN n.IsPaid = 1 THEN DATEADD(MINUTE, 15, n.DoneAt) ELSE n.DoneAt END
    FROM Numbered n;
END
GO

PRINT N'PetCare Hub database & seed data initialized successfully.';
GO
