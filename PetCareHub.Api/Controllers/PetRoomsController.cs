using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/pet-rooms")]
public class PetRoomsController : ApiControllerBase
{
    private readonly IBoardingService _service;

    public PetRoomsController(IBoardingService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<PetRoomDto>>> GetAll(
        [FromQuery] string? roomType,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        // Chỉ Admin/Staff mới xem được phòng ngừng hoạt động
        var rooms = await _service.GetRoomsAsync(roomType, includeInactive && IsStaffOrAdmin(), cancellationToken);
        return Ok(rooms);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<PetRoomDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetRoomByIdAsync(id, cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpGet("available")]
    [AllowAnonymous]
    public async Task<ActionResult<List<PetRoomDto>>> GetAvailable(
        [FromQuery] DateOnly? checkIn,
        [FromQuery] DateOnly? checkOut,
        [FromQuery] int? petId,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetAvailableRoomsAsync(checkIn, checkOut, petId, cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PetRoomDto>> Create(
        [FromBody] CreatePetRoomRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateRoomAsync(request, cancellationToken);
        if (!result.Success) return ErrorMessage(result.StatusCode, result.Message!);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PetRoomDto>> Update(
        int id,
        [FromBody] CreatePetRoomRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateRoomAsync(id, request, cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteRoomAsync(id, cancellationToken);
        return result.Success ? NoContent() : ErrorMessage(result.StatusCode, result.Message!);
    }
}
