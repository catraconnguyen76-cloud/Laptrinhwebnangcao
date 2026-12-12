using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/invoices")]
[Authorize]
public class InvoicesController : ApiControllerBase
{
    private readonly IInvoiceService _service;

    public InvoicesController(IInvoiceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetInvoicesAsync(
            GetCurrentUserId(), IsStaffOrAdmin(), status, search, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetInvoiceByIdAsync(id, GetCurrentUserId(), IsStaffOrAdmin(), cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpPatch("{id:int}/pay")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<ActionResult<InvoiceDetailDto>> Pay(
        int id,
        [FromBody] PayInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.PayAsync(id, request, GetCurrentUserId(), cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }

    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<InvoiceDetailDto>> Cancel(
        int id,
        [FromBody] CancelInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CancelAsync(id, request, cancellationToken);
        return result.Success ? Ok(result.Data) : ErrorMessage(result.StatusCode, result.Message!);
    }
}
