using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Data;

/// <summary>
/// Bổ sung bảng PetRooms, Boardings cho database đã tạo từ trước
/// (EnsureCreated không tự thêm bảng mới vào database cũ) và seed dữ liệu mẫu.
/// </summary>
public static class HotelSchemaInitializer
{
    private const string CreateTablesSql = """
        IF OBJECT_ID(N'dbo.PetRooms', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.PetRooms (
                Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PetRooms PRIMARY KEY,
                Code           NVARCHAR(20)      NOT NULL,
                Name           NVARCHAR(100)     NOT NULL,
                RoomType       NVARCHAR(20)      NOT NULL,
                PricePerNight  DECIMAL(18,0)     NOT NULL,
                Description    NVARCHAR(500)     NULL,
                ImageUrl       NVARCHAR(500)     NULL,
                Status         NVARCHAR(20)      NOT NULL CONSTRAINT DF_PetRooms_Status DEFAULT (N'Available'),
                IsActive       BIT               NOT NULL CONSTRAINT DF_PetRooms_IsActive DEFAULT (1),
                CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_PetRooms_CreatedAt DEFAULT (GETUTCDATE())
            );
            CREATE UNIQUE INDEX IX_PetRooms_Code ON dbo.PetRooms(Code);
        END;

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
                Status            NVARCHAR(20)      NOT NULL CONSTRAINT DF_Boardings_Status DEFAULT (N'Pending'),
                CustomerNotes     NVARCHAR(500)     NULL,
                StaffNotes        NVARCHAR(500)     NULL,
                ActualCheckInAt   DATETIME2         NULL,
                ActualCheckOutAt  DATETIME2         NULL,
                CreatedAt         DATETIME2         NOT NULL CONSTRAINT DF_Boardings_CreatedAt DEFAULT (GETUTCDATE()),
                UpdatedAt         DATETIME2         NOT NULL CONSTRAINT DF_Boardings_UpdatedAt DEFAULT (GETUTCDATE()),
                CONSTRAINT CK_Boardings_Dates CHECK (CheckOutDate > CheckInDate)
            );
            CREATE UNIQUE INDEX IX_Boardings_BoardingCode ON dbo.Boardings(BoardingCode);
            CREATE INDEX IX_Boardings_RoomId_CheckInDate_CheckOutDate ON dbo.Boardings(RoomId, CheckInDate, CheckOutDate);
            CREATE INDEX IX_Boardings_CustomerId ON dbo.Boardings(CustomerId);
            CREATE INDEX IX_Boardings_PetId ON dbo.Boardings(PetId);
        END;
        """;

    public static async Task InitializeAsync(PetCareDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync(CreateTablesSql);

        if (!await db.PetRooms.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.PetRooms.AddRange(
                new PetRoom { Code = "S01", Name = "Phòng Chó nhỏ Tiêu chuẩn 01", RoomType = "Chó nhỏ", PricePerNight = 150000, Description = "Chuồng 80x60cm, đệm êm, camera theo dõi 24/7.", ImageUrl = "/images/service-hotel.jpg", CreatedAt = now },
                new PetRoom { Code = "S02", Name = "Phòng Chó nhỏ Tiêu chuẩn 02", RoomType = "Chó nhỏ", PricePerNight = 150000, Description = "Chuồng 80x60cm, đệm êm, camera theo dõi 24/7.", ImageUrl = "/images/service-hotel.jpg", CreatedAt = now },
                new PetRoom { Code = "S03", Name = "Phòng Chó nhỏ VIP", RoomType = "Chó nhỏ", PricePerNight = 220000, Description = "Phòng riêng có điều hòa, dắt đi dạo 2 lần/ngày.", ImageUrl = "/images/service-hotel.jpg", CreatedAt = now },
                new PetRoom { Code = "L01", Name = "Phòng Chó lớn Tiêu chuẩn", RoomType = "Chó lớn", PricePerNight = 250000, Description = "Phòng 2x1.5m cho chó trên 10kg, sân chơi riêng.", ImageUrl = "/images/service-hotel.jpg", CreatedAt = now },
                new PetRoom { Code = "L02", Name = "Phòng Chó lớn VIP", RoomType = "Chó lớn", PricePerNight = 350000, Description = "Phòng rộng có điều hòa, tắm sấy khi trả phòng.", ImageUrl = "/images/service-hotel.jpg", CreatedAt = now },
                new PetRoom { Code = "C01", Name = "Phòng Mèo Tiêu chuẩn 01", RoomType = "Mèo", PricePerNight = 120000, Description = "Cat condo 3 tầng, khay cát riêng, khu yên tĩnh tách biệt chó.", ImageUrl = "/images/pet-cat.jpg", CreatedAt = now },
                new PetRoom { Code = "C02", Name = "Phòng Mèo Tiêu chuẩn 02", RoomType = "Mèo", PricePerNight = 120000, Description = "Cat condo 3 tầng, khay cát riêng, khu yên tĩnh tách biệt chó.", ImageUrl = "/images/pet-cat.jpg", CreatedAt = now },
                new PetRoom { Code = "C03", Name = "Phòng Mèo VIP", RoomType = "Mèo", PricePerNight = 180000, Description = "Phòng kính riêng, cây cào móng, đồ chơi tương tác.", ImageUrl = "/images/pet-cat.jpg", CreatedAt = now, Status = "Maintenance" });
            await db.SaveChangesAsync();
        }

        if (!await db.Boardings.AnyAsync())
        {
            await SeedSampleBoardingsAsync(db);
        }
    }

    private static async Task SeedSampleBoardingsAsync(PetCareDbContext db)
    {
        var customer = await db.Users.FirstOrDefaultAsync(u => u.Email == "khachhang@petcarehub.vn");
        if (customer is null) return;

        var pets = await db.Pets.Where(p => p.OwnerId == customer.Id && p.IsActive).ToListAsync();
        var dog = pets.FirstOrDefault(p => p.Species == "Chó");
        var cat = pets.FirstOrDefault(p => p.Species == "Mèo");
        var rooms = await db.PetRooms.ToDictionaryAsync(r => r.Code);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.UtcNow;

        Boarding Make(string code, Pet pet, PetRoom room, DateOnly checkIn, int nights, string status) => new()
        {
            BoardingCode = code,
            CustomerId = customer.Id,
            PetId = pet.Id,
            RoomId = room.Id,
            CheckInDate = checkIn,
            CheckOutDate = checkIn.AddDays(nights),
            Nights = nights,
            PricePerNight = room.PricePerNight,
            TotalPrice = room.PricePerNight * nights,
            Status = status,
            ActualCheckInAt = status is "CheckedIn" or "CheckedOut" ? now.AddDays(-nights) : null,
            ActualCheckOutAt = status == "CheckedOut" ? now.AddDays(-1) : null,
            CreatedAt = now.AddDays(-10),
            UpdatedAt = now
        };

        if (dog is not null && rooms.TryGetValue("L01", out var l01))
        {
            var inDate = today.AddDays(-6);
            db.Boardings.Add(Make($"BD-{inDate:yyyyMMdd}-001", dog, l01, inDate, 3, "CheckedOut"));
        }

        if (cat is not null && rooms.TryGetValue("C01", out var c01))
        {
            var inDate = today.AddDays(-1);
            db.Boardings.Add(Make($"BD-{inDate:yyyyMMdd}-001", cat, c01, inDate, 3, "CheckedIn"));
        }

        if (dog is not null && rooms.TryGetValue("L02", out var l02))
        {
            var inDate = today.AddDays(5);
            db.Boardings.Add(Make($"BD-{inDate:yyyyMMdd}-001", dog, l02, inDate, 2, "Pending"));
        }

        await db.SaveChangesAsync();
    }
}
