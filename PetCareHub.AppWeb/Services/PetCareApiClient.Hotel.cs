using PetCareHub.AppWeb.Models;

namespace PetCareHub.AppWeb.Services;

// Phần mở rộng của PetCareApiClient cho module Khách sạn thú cưng
public partial class PetCareApiClient
{
    // Pet Rooms
    public Task<ApiResult<List<PetRoomDto>>> GetPetRoomsAsync(string? roomType = null, bool includeInactive = false)
    {
        var query = new List<string> { $"includeInactive={includeInactive.ToString().ToLowerInvariant()}" };
        if (!string.IsNullOrWhiteSpace(roomType)) query.Add($"roomType={Uri.EscapeDataString(roomType)}");
        return SendAsync<List<PetRoomDto>>(HttpMethod.Get, "/api/pet-rooms?" + string.Join("&", query));
    }

    public Task<ApiResult<List<PetRoomDto>>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? petId = null)
    {
        var path = $"/api/pet-rooms/available?checkIn={checkIn:yyyy-MM-dd}&checkOut={checkOut:yyyy-MM-dd}";
        if (petId.HasValue) path += $"&petId={petId.Value}";
        return SendAsync<List<PetRoomDto>>(HttpMethod.Get, path, useAuth: false);
    }

    public Task<ApiResult<PetRoomDto>> CreatePetRoomAsync(CreatePetRoomRequest req) =>
        SendAsync<PetRoomDto>(HttpMethod.Post, "/api/pet-rooms", req);

    public Task<ApiResult<PetRoomDto>> UpdatePetRoomAsync(int id, CreatePetRoomRequest req) =>
        SendAsync<PetRoomDto>(HttpMethod.Put, $"/api/pet-rooms/{id}", req);

    public Task<ApiResult<bool>> DeletePetRoomAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/pet-rooms/{id}");

    // Boardings
    public Task<ApiResult<PagedResult<BoardingDto>>> GetBoardingsAsync(
        string? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        return SendAsync<PagedResult<BoardingDto>>(HttpMethod.Get, "/api/boardings?" + string.Join("&", query));
    }

    public Task<ApiResult<BoardingDto>> CreateBoardingAsync(CreateBoardingRequest req) =>
        SendAsync<BoardingDto>(HttpMethod.Post, "/api/boardings", req);

    public Task<ApiResult<BoardingDto>> UpdateBoardingStatusAsync(int id, UpdateBoardingStatusRequest req) =>
        SendAsync<BoardingDto>(HttpMethod.Patch, $"/api/boardings/{id}/status", req);
}
