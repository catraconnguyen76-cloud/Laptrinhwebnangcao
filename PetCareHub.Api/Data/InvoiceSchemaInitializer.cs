using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Data;

/// <summary>
/// Bổ sung bảng Invoices cho database đã tạo từ trước
/// (EnsureCreated không tự thêm bảng mới vào database cũ) và seed hóa đơn
/// cho các lịch hẹn Completed, lượt lưu trú CheckedOut đang có.
/// Chạy sau HotelSchemaInitializer vì Invoices tham chiếu bảng Boardings.
/// </summary>
public static class InvoiceSchemaInitializer
{
    private const string CreateTableSql = """
        IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Invoices (
                Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Invoices PRIMARY KEY,
                InvoiceCode         NVARCHAR(20)      NOT NULL,
                CustomerId          INT               NOT NULL CONSTRAINT FK_Invoices_Users_CustomerId REFERENCES dbo.Users(Id),
                AppointmentId       INT               NULL     CONSTRAINT FK_Invoices_Appointments_AppointmentId REFERENCES dbo.Appointments(Id),
                BoardingId          INT               NULL     CONSTRAINT FK_Invoices_Boardings_BoardingId REFERENCES dbo.Boardings(Id),
                TotalAmount         DECIMAL(18,0)     NOT NULL,
                Status              NVARCHAR(20)      NOT NULL CONSTRAINT DF_Invoices_Status DEFAULT (N'Unpaid'),
                PaymentMethod       NVARCHAR(20)      NULL,
                PaidAt              DATETIME2         NULL,
                CollectedByStaffId  INT               NULL     CONSTRAINT FK_Invoices_Users_CollectedByStaffId REFERENCES dbo.Users(Id),
                Notes               NVARCHAR(500)     NULL,
                CreatedAt           DATETIME2         NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT (GETUTCDATE()),
                UpdatedAt           DATETIME2         NOT NULL CONSTRAINT DF_Invoices_UpdatedAt DEFAULT (GETUTCDATE()),
                CONSTRAINT CK_Invoices_Source CHECK ((AppointmentId IS NOT NULL AND BoardingId IS NULL) OR (AppointmentId IS NULL AND BoardingId IS NOT NULL)),
                CONSTRAINT CK_Invoices_Status CHECK (Status IN (N'Unpaid', N'Paid', N'Cancelled')),
                CONSTRAINT CK_Invoices_PaymentMethod CHECK (PaymentMethod IS NULL OR PaymentMethod IN (N'Cash', N'Transfer'))
            );
            CREATE UNIQUE INDEX IX_Invoices_InvoiceCode ON dbo.Invoices(InvoiceCode);
            CREATE UNIQUE INDEX IX_Invoices_AppointmentId ON dbo.Invoices(AppointmentId) WHERE AppointmentId IS NOT NULL;
            CREATE UNIQUE INDEX IX_Invoices_BoardingId ON dbo.Invoices(BoardingId) WHERE BoardingId IS NOT NULL;
            CREATE INDEX IX_Invoices_CustomerId ON dbo.Invoices(CustomerId);
            CREATE INDEX IX_Invoices_CollectedByStaffId ON dbo.Invoices(CollectedByStaffId);
        END;
        """;

    public static async Task InitializeAsync(PetCareDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync(CreateTableSql);

        if (!await db.Invoices.AnyAsync())
        {
            await SeedSampleInvoicesAsync(db);
        }
    }

    // Nguồn cũ được lập hóa đơn theo thứ tự thời điểm hoàn thành.
    // Khoảng 1/3 nguồn gần nhất (tối thiểu 1) để Unpaid cho phần demo thu tiền, còn lại Paid.
    private static async Task SeedSampleInvoicesAsync(PetCareDbContext db)
    {
        var appointmentSources = await db.Appointments
            .AsNoTracking()
            .Where(a => a.Status == "Completed")
            .Select(a => new SeedSource(a.CustomerId, a.Id, null, a.TotalPrice, a.UpdatedAt, a.StaffId))
            .ToListAsync();

        var boardingSources = await db.Boardings
            .AsNoTracking()
            .Where(b => b.Status == "CheckedOut")
            .Select(b => new SeedSource(b.CustomerId, null, b.Id, b.TotalPrice, b.ActualCheckOutAt ?? b.UpdatedAt, null))
            .ToListAsync();

        var sources = appointmentSources
            .Concat(boardingSources)
            .OrderBy(s => s.DoneAt)
            .ThenBy(s => s.AppointmentId ?? 0)
            .ThenBy(s => s.BoardingId ?? 0)
            .ToList();

        if (sources.Count == 0) return;

        var defaultStaffId = await db.Users
            .Where(u => u.IsActive && u.Role == "Staff")
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();

        var unpaidCount = Math.Max(1, sources.Count / 3);
        var seqByDate = new Dictionary<DateOnly, int>();

        for (var index = 0; index < sources.Count; index++)
        {
            var s = sources[index];
            var doneAtUtc = DateTime.SpecifyKind(s.DoneAt, DateTimeKind.Utc);
            var codeDate = DateOnly.FromDateTime(doneAtUtc.ToLocalTime());
            seqByDate[codeDate] = seqByDate.GetValueOrDefault(codeDate) + 1;

            var recentRank = sources.Count - index; // 1 = hoàn thành gần nhất
            var isPaid = recentRank > unpaidCount;
            var paidAt = isPaid ? doneAtUtc.AddMinutes(15) : (DateTime?)null;

            db.Invoices.Add(new Invoice
            {
                InvoiceCode = $"HD-{codeDate:yyyyMMdd}-{seqByDate[codeDate]:D3}",
                CustomerId = s.CustomerId,
                AppointmentId = s.AppointmentId,
                BoardingId = s.BoardingId,
                TotalAmount = s.TotalPrice,
                Status = isPaid ? "Paid" : "Unpaid",
                PaymentMethod = isPaid ? (recentRank % 2 == 0 ? "Cash" : "Transfer") : null,
                PaidAt = paidAt,
                CollectedByStaffId = isPaid ? s.StaffId ?? defaultStaffId : null,
                CreatedAt = doneAtUtc,
                UpdatedAt = paidAt ?? doneAtUtc
            });
        }

        await db.SaveChangesAsync();
    }

    private sealed record SeedSource(
        int CustomerId, int? AppointmentId, int? BoardingId, decimal TotalPrice, DateTime DoneAt, int? StaffId);
}
