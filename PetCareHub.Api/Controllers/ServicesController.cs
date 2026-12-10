using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/services")]
public class ServicesController : ApiControllerBase
{
    private static readonly string[] ActiveAppointmentStatuses = ["Pending", "Confirmed", "InProgress"];

    private readonly PetCareDbContext _db;

    public ServicesController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ServiceDto>>> GetAll(
        [FromQuery] int? categoryId,
        [FromQuery] string? petType,
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? featured,
        [FromQuery] bool includeInactive = false,
        [FromQuery] string? sort = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Services
            .AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Reviews)
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(s => s.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(petType))
        {
            var normalizedPetType = petType.Trim();
            if (normalizedPetType.Equals("Dog", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(s => s.PetTypeTarget == "Dog" || s.PetTypeTarget == "All");
            }
            else if (normalizedPetType.Equals("Cat", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(s => s.PetTypeTarget == "Cat" || s.PetTypeTarget == "All");
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s =>
                s.Name.Contains(term) ||
                (s.Description != null && s.Description.Contains(term)));
        }

        if (minPrice.HasValue)
        {
            query = query.Where(s => s.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(s => s.Price <= maxPrice.Value);
        }

        if (featured.HasValue)
        {
            query = query.Where(s => s.IsFeatured == featured.Value);
        }

        query = sort?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => query.OrderBy(s => s.Price).ThenBy(s => s.Id),
            "price_desc" => query.OrderByDescending(s => s.Price).ThenBy(s => s.Id),
            "name" => query.OrderBy(s => s.Name).ThenBy(s => s.Id),
            "duration" => query.OrderBy(s => s.DurationMinutes).ThenBy(s => s.Id),
            _ => query.OrderByDescending(s => s.IsFeatured).ThenBy(s => s.CategoryId).ThenBy(s => s.Id)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var services = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<ServiceDto>
        {
            Items = services.Select(DtoMapper.ToServiceDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ServiceDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var service = await _db.Services
            .AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Reviews)
                .ThenInclude(r => r.Customer)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (service is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy dịch vụ.");
        }

        var baseDto = DtoMapper.ToServiceDto(service);
        return Ok(new ServiceDetailDto
        {
            Id = baseDto.Id,
            CategoryId = baseDto.CategoryId,
            CategoryName = baseDto.CategoryName,
            Name = baseDto.Name,
            Description = baseDto.Description,
            Price = baseDto.Price,
            DurationMinutes = baseDto.DurationMinutes,
            PetTypeTarget = baseDto.PetTypeTarget,
            ImageUrl = baseDto.ImageUrl,
            IsFeatured = baseDto.IsFeatured,
            IsActive = baseDto.IsActive,
            AverageRating = baseDto.AverageRating,
            ReviewCount = baseDto.ReviewCount,
            CreatedAt = baseDto.CreatedAt,
            RecentReviews = service.Reviews
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .Select(DtoMapper.ToReviewDto)
                .ToList()
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ServiceDto>> Create(
        [FromBody] CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var category = await _db.ServiceCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Danh mục dịch vụ không tồn tại.");
        }

        var service = new Service
        {
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Price = request.Price,
            DurationMinutes = request.DurationMinutes,
            PetTypeTarget = request.PetTypeTarget,
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? "/images/service-grooming.jpg" : request.ImageUrl.Trim(),
            IsFeatured = request.IsFeatured,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync(cancellationToken);

        service.Category = category;
        return CreatedAtAction(nameof(GetById), new { id = service.Id }, DtoMapper.ToServiceDto(service));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ServiceDto>> Update(
        int id,
        [FromBody] UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await _db.Services
            .Include(s => s.Reviews)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (service is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy dịch vụ.");
        }

        var category = await _db.ServiceCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Danh mục dịch vụ không tồn tại.");
        }

        service.CategoryId = request.CategoryId;
        service.Name = request.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        service.Price = request.Price;
        service.DurationMinutes = request.DurationMinutes;
        service.PetTypeTarget = request.PetTypeTarget;
        service.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? service.ImageUrl : request.ImageUrl.Trim();
        service.IsFeatured = request.IsFeatured;
        service.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        service.Category = category;
        return Ok(DtoMapper.ToServiceDto(service));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy dịch vụ.");
        }

        var hasActiveAppointments = await _db.AppointmentItems.AnyAsync(
            i => i.ServiceId == id && ActiveAppointmentStatuses.Contains(i.Appointment!.Status),
            cancellationToken);

        if (hasActiveAppointments)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Không thể xóa dịch vụ đang có trong lịch hẹn hoạt động.");
        }

        var hasHistory = await _db.AppointmentItems.AnyAsync(i => i.ServiceId == id, cancellationToken)
            || await _db.Reviews.AnyAsync(r => r.ServiceId == id, cancellationToken);

        if (hasHistory)
        {
            service.IsActive = false;
        }
        else
        {
            _db.Services.Remove(service);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
