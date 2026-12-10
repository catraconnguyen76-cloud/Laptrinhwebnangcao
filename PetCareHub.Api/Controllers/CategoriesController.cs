using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/categories")]
public class CategoriesController : ApiControllerBase
{
    private readonly PetCareDbContext _db;

    public CategoriesController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ServiceCategories.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        var items = await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                IconName = c.IconName,
                DisplayOrder = c.DisplayOrder,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count(s => includeInactive || s.IsActive)
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CategoryDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _db.ServiceCategories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                IconName = c.IconName,
                DisplayOrder = c.DisplayOrder,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count(s => s.IsActive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy danh mục.");
        }

        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Create(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? DtoMapper.GenerateSlug(request.Name)
            : DtoMapper.GenerateSlug(request.Slug);

        if (await _db.ServiceCategories.AnyAsync(c => c.Slug == slug, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status409Conflict, $"Slug '{slug}' đã tồn tại.");
        }

        var category = new ServiceCategory
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IconName = string.IsNullOrWhiteSpace(request.IconName) ? null : request.IconName.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            IconName = category.IconName,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive,
            ServiceCount = 0
        };

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Update(
        int id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy danh mục.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? DtoMapper.GenerateSlug(request.Name)
            : DtoMapper.GenerateSlug(request.Slug);

        if (await _db.ServiceCategories.AnyAsync(c => c.Slug == slug && c.Id != id, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status409Conflict, $"Slug '{slug}' đã tồn tại.");
        }

        category.Name = request.Name.Trim();
        category.Slug = slug;
        category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        category.IconName = string.IsNullOrWhiteSpace(request.IconName) ? null : request.IconName.Trim();
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        var serviceCount = await _db.Services.CountAsync(s => s.CategoryId == id && s.IsActive, cancellationToken);
        return Ok(new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            IconName = category.IconName,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive,
            ServiceCount = serviceCount
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy danh mục.");
        }

        if (await _db.Services.AnyAsync(s => s.CategoryId == id, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Không thể xóa danh mục đang chứa dịch vụ.");
        }

        _db.ServiceCategories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
