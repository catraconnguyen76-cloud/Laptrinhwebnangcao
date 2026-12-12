using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly PetCareDbContext _db;

    public InvoiceRepository(PetCareDbContext db)
    {
        _db = db;
    }

    // Dữ liệu cho danh sách: khách hàng, người thu tiền, nguồn hóa đơn và thú cưng
    private IQueryable<Invoice> WithIncludes() =>
        _db.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.CollectedByStaff)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.Pet)
            .Include(i => i.Boarding)
                .ThenInclude(b => b!.Pet);

    public async Task<(List<Invoice> Items, int TotalCount)> GetPagedAsync(
        int? customerId, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = WithIncludes();

        if (customerId.HasValue)
        {
            query = query.Where(i => i.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = status.Trim();
            query = query.Where(i => i.Status == s);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(i =>
                i.InvoiceCode.Contains(term) ||
                i.Customer!.FullName.Contains(term) ||
                (i.Customer.Phone != null && i.Customer.Phone.Contains(term)) ||
                (i.Appointment != null && (i.Appointment.BookingCode.Contains(term) || i.Appointment.Pet!.Name.Contains(term))) ||
                (i.Boarding != null && (i.Boarding.BoardingCode.Contains(term) || i.Boarding.Pet!.Name.Contains(term))));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<Invoice?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _db.Invoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    // Chi tiết để in hóa đơn: thêm các dòng dịch vụ của lịch hẹn và phòng của lượt lưu trú
    public Task<Invoice?> GetDetailAsync(int id, CancellationToken cancellationToken) =>
        WithIncludes()
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.Staff)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.Items)
                    .ThenInclude(item => item.Service)
            .Include(i => i.Boarding)
                .ThenInclude(b => b!.Room)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<Invoice?> GetByAppointmentIdAsync(int appointmentId, CancellationToken cancellationToken) =>
        _db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.AppointmentId == appointmentId, cancellationToken);

    public Task<Invoice?> GetByBoardingIdAsync(int boardingId, CancellationToken cancellationToken) =>
        _db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.BoardingId == boardingId, cancellationToken);

    public Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken cancellationToken) =>
        _db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken);

    public Task<Boarding?> GetBoardingAsync(int boardingId, CancellationToken cancellationToken) =>
        _db.Boardings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == boardingId, cancellationToken);

    public Task<List<string>> GetCodesWithPrefixAsync(string prefix, CancellationToken cancellationToken) =>
        _db.Invoices
            .AsNoTracking()
            .Where(i => i.InvoiceCode.StartsWith(prefix))
            .Select(i => i.InvoiceCode)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken) =>
        await _db.Invoices.AddAsync(invoice, cancellationToken);

    public void Detach(Invoice invoice) => _db.Entry(invoice).State = EntityState.Detached;

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _db.SaveChangesAsync(cancellationToken);
}
