using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public interface IBoardingRepository
{
    Task<(List<Boarding> Items, int TotalCount)> GetPagedAsync(
        int? customerId, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<Boarding?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Boarding?> GetDetailAsync(int id, CancellationToken cancellationToken);
    Task<HashSet<int>> GetBusyRoomIdsAsync(DateOnly checkIn, DateOnly checkOut, int? excludeBoardingId, CancellationToken cancellationToken);
    Task<bool> PetHasOverlapAsync(int petId, DateOnly checkIn, DateOnly checkOut, int? excludeBoardingId, CancellationToken cancellationToken);
    Task<List<string>> GetCodesWithPrefixAsync(string prefix, CancellationToken cancellationToken);
    Task<Pet?> GetPetAsync(int petId, CancellationToken cancellationToken);
    Task AddAsync(Boarding boarding, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
