using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public class PetRoomRepository : IPetRoomRepository
{
    private readonly PetCareDbContext _db;

    public PetRoomRepository(PetCareDbContext db)
    {
        _db = db;
    }

    public async Task<List<PetRoom>> GetAllAsync(string? roomType, bool includeInactive, CancellationToken cancellationToken)
    {
        var query = _db.PetRooms.AsNoTracking().AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(r => r.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(roomType))
        {
            var type = roomType.Trim();
            query = query.Where(r => r.RoomType == type);
        }

        return await query
            .OrderBy(r => r.RoomType)
            .ThenBy(r => r.Code)
            .ToListAsync(cancellationToken);
    }

    public Task<PetRoom?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _db.PetRooms.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken cancellationToken) =>
        _db.PetRooms.AnyAsync(
            r => r.Code == code && (!excludeId.HasValue || r.Id != excludeId.Value),
            cancellationToken);

    public Task<bool> HasBoardingsAsync(int roomId, CancellationToken cancellationToken) =>
        _db.Boardings.AnyAsync(b => b.RoomId == roomId, cancellationToken);

    public async Task AddAsync(PetRoom room, CancellationToken cancellationToken) =>
        await _db.PetRooms.AddAsync(room, cancellationToken);

    public void Remove(PetRoom room) => _db.PetRooms.Remove(room);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _db.SaveChangesAsync(cancellationToken);
}
