using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/reviews")]
public class ReviewsController : ApiControllerBase
{
    private readonly PetCareDbContext _db;

    public ReviewsController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetAll(
        [FromQuery] int? serviceId,
        [FromQuery] int? rating,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Service)
            .AsQueryable();

        if (serviceId.HasValue)
        {
            query = query.Where(r => r.ServiceId == serviceId.Value);
        }

        if (rating.HasValue)
        {
            query = query.Where(r => r.Rating == rating.Value);
        }

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(reviews.Select(DtoMapper.ToReviewDto).ToList());
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ReviewDto>> Create(
        [FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Items)
            .Include(a => a.Review)
            .FirstOrDefaultAsync(a => a.Id == request.AppointmentId, cancellationToken);

        if (appointment is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        var currentUserId = GetCurrentUserId();
        if (appointment.CustomerId != currentUserId)
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn chỉ có thể đánh giá lịch hẹn của chính mình.");
        }

        if (appointment.Status != "Completed")
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Chỉ có thể đánh giá lịch hẹn đã hoàn thành.");
        }

        if (appointment.Review is not null ||
            await _db.Reviews.AnyAsync(r => r.AppointmentId == request.AppointmentId, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Lịch hẹn này đã được đánh giá trước đó.");
        }

        var serviceId = request.ServiceId
            ?? appointment.Items.OrderBy(i => i.Id).Select(i => (int?)i.ServiceId).FirstOrDefault();

        if (!serviceId.HasValue || !await _db.Services.AnyAsync(s => s.Id == serviceId.Value, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Dịch vụ được đánh giá không hợp lệ.");
        }

        var review = new Review
        {
            AppointmentId = appointment.Id,
            CustomerId = currentUserId,
            ServiceId = serviceId.Value,
            Rating = request.Rating,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Service)
            .FirstAsync(r => r.Id == review.Id, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, DtoMapper.ToReviewDto(created));
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy đánh giá.");
        }

        if (!IsAdmin() && review.CustomerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xóa đánh giá này.");
        }

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
