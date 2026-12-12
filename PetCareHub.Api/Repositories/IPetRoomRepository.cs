using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public interface IPetRoomRepository
{
    Task<List<PetRoom>> GetAllAsync(string? roomType, bool includeInactive, CancellationToken cancellationToken);
    Task<PetRoom?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken cancellationToken);
    Task<bool> HasBoardingsAsync(int roomId, CancellationToken cancellationToken);
    Task AddAsync(PetRoom room, CancellationToken cancellationToken);
    void Remove(PetRoom room);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
