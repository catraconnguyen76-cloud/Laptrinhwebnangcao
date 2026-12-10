using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/pets")]
[Authorize]
public class PetsController : ApiControllerBase
{
    private static readonly string[] ActiveAppointmentStatuses = ["Pending", "Confirmed", "InProgress"];

    private readonly PetCareDbContext _db;

    public PetsController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> GetAll(
        [FromQuery] int? ownerId,
        [FromQuery] string? species,
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (!IsStaffOrAdmin())
        {
            var currentUserId = GetCurrentUserId();
            query = query.Where(p => p.OwnerId == currentUserId);
        }
        else if (ownerId.HasValue)
        {
            query = query.Where(p => p.OwnerId == ownerId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(species))
        {
            var trimmedSpecies = species.Trim();
            query = query.Where(p => p.Species == trimmedSpecies);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Breed != null && p.Breed.Contains(term)) ||
                (p.Owner != null && p.Owner.FullName.Contains(term)));
        }

        var pets = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return Ok(pets.Select(DtoMapper.ToPetDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PetDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.HealthRecords)
                .ThenInclude(h => h.Staff)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Staff)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Items)
                    .ThenInclude(i => i.Service)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (pet is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!IsStaffOrAdmin() && pet.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xem thông tin thú cưng này.");
        }

        var baseDto = DtoMapper.ToPetDto(pet);
        return Ok(new PetDetailDto
        {
            Id = baseDto.Id,
            OwnerId = baseDto.OwnerId,
            OwnerName = baseDto.OwnerName,
            Name = baseDto.Name,
            Species = baseDto.Species,
            Breed = baseDto.Breed,
            Gender = baseDto.Gender,
            BirthDate = baseDto.BirthDate,
            WeightKg = baseDto.WeightKg,
            Color = baseDto.Color,
            MedicalNotes = baseDto.MedicalNotes,
            AvatarUrl = baseDto.AvatarUrl,
            IsActive = baseDto.IsActive,
            CreatedAt = baseDto.CreatedAt,
            HealthRecords = pet.HealthRecords
                .OrderByDescending(h => h.RecordedAt)
                .Select(DtoMapper.ToHealthRecordDto)
                .ToList(),
            RecentAppointments = pet.Appointments
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.TimeSlot)
                .Take(10)
                .Select(a => new AppointmentSummaryDto
                {
                    Id = a.Id,
                    BookingCode = a.BookingCode,
                    AppointmentDate = a.AppointmentDate,
                    TimeSlot = a.TimeSlot,
                    Status = a.Status,
                    TotalPrice = a.TotalPrice,
                    TotalDurationMinutes = a.TotalDurationMinutes,
                    StaffName = a.Staff?.FullName,
                    ServiceNames = a.Items
                        .OrderBy(i => i.Id)
                        .Select(i => i.Service?.Name ?? string.Empty)
                        .Where(name => !string.IsNullOrEmpty(name))
                        .ToList()
                })
                .ToList()
        });
    }

    [HttpPost]
    public async Task<ActionResult<PetDto>> Create(
        [FromBody] CreatePetRequest request,
        CancellationToken cancellationToken)
    {
        var targetOwnerId = GetCurrentUserId();
        if (IsStaffOrAdmin() && request.OwnerId.HasValue)
        {
            targetOwnerId = request.OwnerId.Value;
        }

        var owner = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetOwnerId && u.IsActive, cancellationToken);

        if (owner is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Chủ nuôi không tồn tại.");
        }

        var species = request.Species.Trim();
        var defaultAvatar = species.Contains("Mèo", StringComparison.OrdinalIgnoreCase) ||
                            species.Contains("Cat", StringComparison.OrdinalIgnoreCase)
            ? "/images/pet-cat.jpg"
            : species.Contains("Chó", StringComparison.OrdinalIgnoreCase) ||
              species.Contains("Dog", StringComparison.OrdinalIgnoreCase)
                ? "/images/pet-dog.jpg"
                : "/images/pet-other.jpg";

        var pet = new Pet
        {
            OwnerId = targetOwnerId,
            Name = request.Name.Trim(),
            Species = species,
            Breed = string.IsNullOrWhiteSpace(request.Breed) ? null : request.Breed.Trim(),
            Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim(),
            BirthDate = request.BirthDate,
            WeightKg = request.WeightKg,
            Color = string.IsNullOrWhiteSpace(request.Color) ? null : request.Color.Trim(),
            MedicalNotes = string.IsNullOrWhiteSpace(request.MedicalNotes) ? null : request.MedicalNotes.Trim(),
            AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? defaultAvatar : request.AvatarUrl.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync(cancellationToken);

        pet.Owner = owner;
        return CreatedAtAction(nameof(GetById), new { id = pet.Id }, DtoMapper.ToPetDto(pet));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PetDto>> Update(
        int id,
        [FromBody] UpdatePetRequest request,
        CancellationToken cancellationToken)
    {
        var pet = await _db.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (pet is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!IsStaffOrAdmin() && pet.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền chỉnh sửa thú cưng này.");
        }

        pet.Name = request.Name.Trim();
        pet.Species = request.Species.Trim();
        pet.Breed = string.IsNullOrWhiteSpace(request.Breed) ? null : request.Breed.Trim();
        pet.Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim();
        pet.BirthDate = request.BirthDate;
        pet.WeightKg = request.WeightKg;
        pet.Color = string.IsNullOrWhiteSpace(request.Color) ? null : request.Color.Trim();
        pet.MedicalNotes = string.IsNullOrWhiteSpace(request.MedicalNotes) ? null : request.MedicalNotes.Trim();
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl))
        {
            pet.AvatarUrl = request.AvatarUrl.Trim();
        }
        if (request.IsActive.HasValue)
        {
            pet.IsActive = request.IsActive.Value;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(DtoMapper.ToPetDto(pet));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pet is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!IsStaffOrAdmin() && pet.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xóa thú cưng này.");
        }

        var hasActiveAppointments = await _db.Appointments.AnyAsync(
            a => a.PetId == id && ActiveAppointmentStatuses.Contains(a.Status),
            cancellationToken);

        if (hasActiveAppointments)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Không thể xóa thú cưng đang có lịch hẹn hoạt động.");
        }

        var hasHistory = await _db.Appointments.AnyAsync(a => a.PetId == id, cancellationToken)
            || await _db.HealthRecords.AnyAsync(h => h.PetId == id, cancellationToken);

        if (hasHistory)
        {
            pet.IsActive = false;
        }
        else
        {
            _db.Pets.Remove(pet);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
