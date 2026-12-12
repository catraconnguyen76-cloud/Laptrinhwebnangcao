using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public class BoardingRepository : IBoardingRepository
{
    // Các trạng thái đang giữ phòng (dùng để kiểm tra trùng lịch)
    public static readonly string[] ActiveStatuses = ["Pending", "Confirmed", "CheckedIn"];

    private readonly PetCareDbContext _db;

    public BoardingRepository(PetCareDbContext db)
    {
        _db = db;
    }

    private IQueryable<Boarding> WithIncludes() =>
        _db.Boardings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Pet)
            .Include(b => b.Room);

    public async Task<(List<Boarding> Items, int TotalCount)> GetPagedAsync(
        int? customerId, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = WithIncludes();

        if (customerId.HasValue)
        {
            query = query.Where(b => b.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = status.Trim();
            query = query.Where(b => b.Status == s);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b =>
                b.BoardingCode.Contains(term) ||
                b.Pet!.Name.Contains(term) ||
                b.Customer!.FullName.Contains(term) ||
                b.Room!.Code.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CheckInDate)
            .ThenByDescending(b => b.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<Boarding?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _db.Boardings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<Boarding?> GetDetailAsync(int id, CancellationToken cancellationToken) =>
        WithIncludes().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    // Hai khoảng [in, out) giao nhau khi: a.In < b.Out && b.In < a.Out
    public async Task<HashSet<int>> GetBusyRoomIdsAsync(
        DateOnly checkIn, DateOnly checkOut, int? excludeBoardingId, CancellationToken cancellationToken)
    {
        var ids = await _db.Boardings
            .AsNoTracking()
            .Where(b => (!excludeBoardingId.HasValue || b.Id != excludeBoardingId.Value)
                        && ActiveStatuses.Contains(b.Status)
                        && b.CheckInDate < checkOut
                        && checkIn < b.CheckOutDate)
            .Select(b => b.RoomId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public Task<bool> PetHasOverlapAsync(
        int petId, DateOnly checkIn, DateOnly checkOut, int? excludeBoardingId, CancellationToken cancellationToken) =>
        _db.Boardings.AnyAsync(
            b => (!excludeBoardingId.HasValue || b.Id != excludeBoardingId.Value)
                 && b.PetId == petId
                 && ActiveStatuses.Contains(b.Status)
                 && b.CheckInDate < checkOut
                 && checkIn < b.CheckOutDate,
            cancellationToken);

    public Task<List<string>> GetCodesWithPrefixAsync(string prefix, CancellationToken cancellationToken) =>
        _db.Boardings
            .AsNoTracking()
            .Where(b => b.BoardingCode.StartsWith(prefix))
            .Select(b => b.BoardingCode)
            .ToListAsync(cancellationToken);

    public Task<Pet?> GetPetAsync(int petId, CancellationToken cancellationToken) =>
        _db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId, cancellationToken);

    public async Task AddAsync(Boarding boarding, CancellationToken cancellationToken) =>
        await _db.Boardings.AddAsync(boarding, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _db.SaveChangesAsync(cancellationToken);
}
