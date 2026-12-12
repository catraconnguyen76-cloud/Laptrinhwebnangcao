using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/boardings")]
[Authorize]
public class BoardingsController : ApiControllerBase
{
    private readonly IBoardingService _service;

    public BoardingsController(IBoardingService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<BoardingDto>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetBoardingsAsync(
            GetCurrentUserId(), IsStaffOrAdmin(), status, search, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BoardingDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetBoardingByIdAsync(id, GetCurrentUserId(), IsStaffOrAdmin(), cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpPost]
    public async Task<ActionResult<BoardingDto>> Create(
        [FromBody] CreateBoardingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateBoardingAsync(request, GetCurrentUserId(), IsStaffOrAdmin(), cancellationToken);
        if (!result.Success) return ErrorMessage(result.StatusCode, result.Message!);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<BoardingDto>> UpdateStatus(
        int id,
        [FromBody] UpdateBoardingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateStatusAsync(id, request, GetCurrentUserId(), IsStaffOrAdmin(), cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }
}
