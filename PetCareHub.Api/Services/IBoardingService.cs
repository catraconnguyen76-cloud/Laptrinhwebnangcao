using PetCareHub.Api.DTOs;

namespace PetCareHub.Api.Services;

public interface IBoardingService
{
    // Phòng lưu trú
    Task<List<PetRoomDto>> GetRoomsAsync(string? roomType, bool includeInactive, CancellationToken cancellationToken);
    Task<ServiceResult<PetRoomDto>> GetRoomByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<List<PetRoomDto>>> GetAvailableRoomsAsync(DateOnly? checkIn, DateOnly? checkOut, int? petId, CancellationToken cancellationToken);
    Task<ServiceResult<PetRoomDto>> CreateRoomAsync(CreatePetRoomRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<PetRoomDto>> UpdateRoomAsync(int id, CreatePetRoomRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteRoomAsync(int id, CancellationToken cancellationToken);

    // Lượt lưu trú
    Task<PagedResult<BoardingDto>> GetBoardingsAsync(int userId, bool isStaff, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<ServiceResult<BoardingDto>> GetBoardingByIdAsync(int id, int userId, bool isStaff, CancellationToken cancellationToken);
    Task<ServiceResult<BoardingDto>> CreateBoardingAsync(CreateBoardingRequest request, int userId, bool isStaff, CancellationToken cancellationToken);
    Task<ServiceResult<BoardingDto>> UpdateStatusAsync(int id, UpdateBoardingStatusRequest request, int userId, bool isStaff, CancellationToken cancellationToken);
}
