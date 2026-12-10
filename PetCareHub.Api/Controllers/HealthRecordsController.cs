using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/health-records")]
[Authorize]
public class HealthRecordsController : ApiControllerBase
{
    private readonly PetCareDbContext _db;

    public HealthRecordsController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<HealthRecordDto>>> GetAll(
        [FromQuery] int? petId,
        [FromQuery] string? recordType,
        [FromQuery] bool upcomingOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = _db.HealthRecords
            .AsNoTracking()
            .Include(h => h.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(h => h.Staff)
            .AsQueryable();

        if (!IsStaffOrAdmin())
        {
            var currentUserId = GetCurrentUserId();
            if (petId.HasValue)
            {
                var petOwnerId = await _db.Pets
                    .AsNoTracking()
                    .Where(p => p.Id == petId.Value)
                    .Select(p => (int?)p.OwnerId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (petOwnerId.HasValue && petOwnerId.Value != currentUserId)
                {
                    return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xem hồ sơ sức khỏe của thú cưng này.");
                }
            }

            query = query.Where(h => h.Pet!.OwnerId == currentUserId);
        }

        if (petId.HasValue)
        {
            query = query.Where(h => h.PetId == petId.Value);
        }

        if (!string.IsNullOrWhiteSpace(recordType))
        {
            var trimmedType = recordType.Trim();
            query = query.Where(h => h.RecordType == trimmedType);
        }

        if (upcomingOnly)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            query = query
                .Where(h => h.NextDueDate != null && h.NextDueDate >= today)
                .OrderBy(h => h.NextDueDate);
        }
        else
        {
            query = query.OrderByDescending(h => h.RecordedAt);
        }

        var records = await query.ToListAsync(cancellationToken);
        return Ok(records.Select(DtoMapper.ToHealthRecordDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HealthRecordDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var record = await _db.HealthRecords
            .AsNoTracking()
            .Include(h => h.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(h => h.Staff)
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (record is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy hồ sơ sức khỏe.");
        }

        if (!IsStaffOrAdmin() && record.Pet!.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xem hồ sơ sức khỏe này.");
        }

        return Ok(DtoMapper.ToHealthRecordDto(record));
    }

    [HttpPost]
    public async Task<ActionResult<HealthRecordDto>> Create(
        [FromBody] CreateHealthRecordRequest request,
        CancellationToken cancellationToken)
    {
        var pet = await _db.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PetId, cancellationToken);

        if (pet is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!IsStaffOrAdmin() && pet.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền tạo hồ sơ cho thú cưng này.");
        }

        if (request.AppointmentId.HasValue)
        {
            var validAppointment = await _db.Appointments.AnyAsync(
                a => a.Id == request.AppointmentId.Value && a.PetId == request.PetId,
                cancellationToken);

            if (!validAppointment)
            {
                return ErrorMessage(StatusCodes.Status400BadRequest, "Lịch hẹn không tồn tại hoặc không thuộc thú cưng này.");
            }
        }

        var record = new HealthRecord
        {
            PetId = request.PetId,
            AppointmentId = request.AppointmentId,
            StaffId = IsStaffOrAdmin() ? GetCurrentUserId() : null,
            RecordType = request.RecordType,
            Title = request.Title.Trim(),
            Diagnosis = string.IsNullOrWhiteSpace(request.Diagnosis) ? null : request.Diagnosis.Trim(),
            Treatment = string.IsNullOrWhiteSpace(request.Treatment) ? null : request.Treatment.Trim(),
            WeightKg = request.WeightKg,
            NextDueDate = request.NextDueDate,
            RecordedAt = DateTime.UtcNow
        };

        _db.HealthRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _db.HealthRecords
            .AsNoTracking()
            .Include(h => h.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(h => h.Staff)
            .FirstAsync(h => h.Id == record.Id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = record.Id }, DtoMapper.ToHealthRecordDto(created));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<ActionResult<HealthRecordDto>> Update(
        int id,
        [FromBody] UpdateHealthRecordRequest request,
        CancellationToken cancellationToken)
    {
        var record = await _db.HealthRecords
            .Include(h => h.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(h => h.Staff)
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (record is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy hồ sơ sức khỏe.");
        }

        record.RecordType = request.RecordType;
        record.Title = request.Title.Trim();
        record.Diagnosis = string.IsNullOrWhiteSpace(request.Diagnosis) ? null : request.Diagnosis.Trim();
        record.Treatment = string.IsNullOrWhiteSpace(request.Treatment) ? null : request.Treatment.Trim();
        record.WeightKg = request.WeightKg;
        record.NextDueDate = request.NextDueDate;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(DtoMapper.ToHealthRecordDto(record));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var record = await _db.HealthRecords.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (record is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy hồ sơ sức khỏe.");
        }

        _db.HealthRecords.Remove(record);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
