using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/appointments")]
public class AppointmentsController : ApiControllerBase
{
    public static readonly string[] ValidTimeSlots =
        ["08:30", "09:30", "10:30", "13:30", "14:30", "15:30", "16:30"];

    private static readonly string[] ActiveStatuses = ["Pending", "Confirmed", "InProgress"];

    private readonly PetCareDbContext _db;
    private readonly IInvoiceService _invoiceService;

    public AppointmentsController(PetCareDbContext db, IInvoiceService invoiceService)
    {
        _db = db;
        _invoiceService = invoiceService;
    }

    [HttpGet("available-slots")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<AvailableSlotDto>>> GetAvailableSlots(
        [FromQuery] DateOnly? date,
        [FromQuery] int? staffId,
        CancellationToken cancellationToken)
    {
        if (!date.HasValue)
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Vui lòng truyền tham số date (YYYY-MM-DD).");
        }

        var activeQuery = _db.Appointments
            .AsNoTracking()
            .Where(a => a.AppointmentDate == date.Value && ActiveStatuses.Contains(a.Status));

        if (staffId.HasValue)
        {
            activeQuery = activeQuery.Where(a => a.StaffId == staffId.Value);
        }

        var countsBySlot = await activeQuery
            .GroupBy(a => a.TimeSlot)
            .Select(g => new { TimeSlot = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TimeSlot, x => x.Count, cancellationToken);

        var activeStaffCount = staffId.HasValue
            ? 1
            : await _db.Users.CountAsync(u => u.Role == "Staff" && u.IsActive, cancellationToken);

        var result = ValidTimeSlots.Select(slot =>
        {
            var booked = countsBySlot.GetValueOrDefault(slot, 0);
            var available = staffId.HasValue
                ? booked == 0
                : activeStaffCount > 0 && booked < activeStaffCount;

            return new AvailableSlotDto
            {
                TimeSlot = slot,
                IsAvailable = available,
                BookedCount = booked
            };
        }).ToList();

        return Ok(result);
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] DateOnly? date,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int? staffId,
        [FromQuery] int? petId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = AppointmentWithIncludes();

        if (!IsStaffOrAdmin())
        {
            var currentUserId = GetCurrentUserId();
            query = query.Where(a => a.CustomerId == currentUserId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var trimmedStatus = status.Trim();
            query = query.Where(a => a.Status == trimmedStatus);
        }

        if (date.HasValue)
        {
            query = query.Where(a => a.AppointmentDate == date.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate <= toDate.Value);
        }

        if (staffId.HasValue)
        {
            query = query.Where(a => a.StaffId == staffId.Value);
        }

        if (petId.HasValue)
        {
            query = query.Where(a => a.PetId == petId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a =>
                a.BookingCode.Contains(term) ||
                a.Pet!.Name.Contains(term) ||
                a.Customer!.FullName.Contains(term) ||
                (a.Staff != null && a.Staff.FullName.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.TimeSlot)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<AppointmentDto>
        {
            Items = items.Select(DtoMapper.ToAppointmentDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<AppointmentDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var appointment = await AppointmentWithIncludes()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        if (!IsStaffOrAdmin() && appointment.CustomerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xem lịch hẹn này.");
        }

        return Ok(DtoMapper.ToAppointmentDto(appointment));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<AppointmentDto>> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!ValidTimeSlots.Contains(request.TimeSlot))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Khung giờ không hợp lệ.");
        }

        var pet = await _db.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PetId, cancellationToken);

        if (pet is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!pet.IsActive)
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Thú cưng không còn hoạt động.");
        }

        if (!IsStaffOrAdmin() && pet.OwnerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền đặt lịch cho thú cưng này.");
        }

        if (request.StaffId.HasValue && !await IsValidActiveStaffAsync(request.StaffId.Value, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Nhân viên được chọn không hợp lệ hoặc không hoạt động.");
        }

        var (items, totalPrice, totalDuration, serviceError) =
            await BuildAppointmentItemsAsync(request.ServiceIds, cancellationToken);

        if (serviceError is not null)
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, serviceError);
        }

        var conflictError = await CheckDoubleBookingConflictAsync(
            request.PetId,
            request.StaffId,
            request.AppointmentDate,
            request.TimeSlot,
            excludeAppointmentId: null,
            cancellationToken);

        if (conflictError is not null)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, conflictError);
        }

        var bookingCode = await GenerateBookingCodeAsync(request.AppointmentDate, cancellationToken);
        var now = DateTime.UtcNow;

        var appointment = new Appointment
        {
            BookingCode = bookingCode,
            CustomerId = pet.OwnerId,
            PetId = pet.Id,
            StaffId = request.StaffId,
            AppointmentDate = request.AppointmentDate,
            TimeSlot = request.TimeSlot,
            TotalDurationMinutes = totalDuration,
            TotalPrice = totalPrice,
            Status = "Pending",
            CustomerNotes = string.IsNullOrWhiteSpace(request.CustomerNotes) ? null : request.CustomerNotes.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            Items = items
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await AppointmentWithIncludes()
            .FirstAsync(a => a.Id == appointment.Id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, DtoMapper.ToAppointmentDto(created));
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<AppointmentDto>> Update(
        int id,
        [FromBody] UpdateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Items)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        if (!IsStaffOrAdmin() && appointment.CustomerId != GetCurrentUserId())
        {
            return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền chỉnh sửa lịch hẹn này.");
        }

        if (appointment.Status is not ("Pending" or "Confirmed"))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Chỉ có thể chỉnh sửa lịch hẹn khi đang ở trạng thái Pending hoặc Confirmed.");
        }

        if (!ValidTimeSlots.Contains(request.TimeSlot))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Khung giờ không hợp lệ.");
        }

        if (request.StaffId.HasValue && !await IsValidActiveStaffAsync(request.StaffId.Value, cancellationToken))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Nhân viên được chọn không hợp lệ hoặc không hoạt động.");
        }

        var conflictError = await CheckDoubleBookingConflictAsync(
            appointment.PetId,
            request.StaffId,
            request.AppointmentDate,
            request.TimeSlot,
            excludeAppointmentId: id,
            cancellationToken);

        if (conflictError is not null)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, conflictError);
        }

        if (request.ServiceIds is not null)
        {
            var (newItems, totalPrice, totalDuration, serviceError) =
                await BuildAppointmentItemsAsync(request.ServiceIds, cancellationToken);

            if (serviceError is not null)
            {
                return ErrorMessage(StatusCodes.Status400BadRequest, serviceError);
            }

            _db.AppointmentItems.RemoveRange(appointment.Items);
            appointment.Items = newItems;
            appointment.TotalPrice = totalPrice;
            appointment.TotalDurationMinutes = totalDuration;
        }

        appointment.StaffId = request.StaffId;
        appointment.AppointmentDate = request.AppointmentDate;
        appointment.TimeSlot = request.TimeSlot;
        appointment.CustomerNotes = string.IsNullOrWhiteSpace(request.CustomerNotes) ? null : request.CustomerNotes.Trim();
        appointment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var updated = await AppointmentWithIncludes()
            .FirstAsync(a => a.Id == id, cancellationToken);

        return Ok(DtoMapper.ToAppointmentDto(updated));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize]
    public async Task<ActionResult<AppointmentDto>> UpdateStatus(
        int id,
        [FromBody] UpdateAppointmentStatusRequest request,
        CancellationToken cancellationToken)
    {
        var appointment = await _db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        if (!IsStaffOrAdmin())
        {
            if (appointment.CustomerId != GetCurrentUserId())
            {
                return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền cập nhật lịch hẹn này.");
            }

            if (request.Status != "Cancelled")
            {
                return ErrorMessage(StatusCodes.Status403Forbidden, "Khách hàng chỉ có quyền hủy lịch hẹn.");
            }

            if (appointment.Status is not ("Pending" or "Confirmed"))
            {
                return ErrorMessage(StatusCodes.Status400BadRequest, "Chỉ có thể hủy lịch hẹn ở trạng thái Pending hoặc Confirmed.");
            }

            appointment.Status = "Cancelled";
            appointment.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            if (appointment.Status is "Completed" or "Cancelled")
            {
                return ErrorMessage(StatusCodes.Status400BadRequest, "Không thể thay đổi trạng thái của lịch hẹn đã hoàn tất hoặc đã hủy.");
            }

            var isAllowedTransition = (appointment.Status, request.Status) switch
            {
                ("Pending", "Confirmed" or "Cancelled") => true,
                ("Confirmed", "InProgress" or "Cancelled") => true,
                ("InProgress", "Completed" or "Cancelled") => true,
                _ => false
            };

            if (!isAllowedTransition)
            {
                return ErrorMessage(
                    StatusCodes.Status400BadRequest,
                    $"Không thể chuyển trạng thái từ '{appointment.Status}' sang '{request.Status}'.");
            }

            if (request.StaffId.HasValue)
            {
                if (!await IsValidActiveStaffAsync(request.StaffId.Value, cancellationToken))
                {
                    return ErrorMessage(StatusCodes.Status400BadRequest, "Nhân viên được chọn không hợp lệ hoặc không hoạt động.");
                }

                if (request.Status != "Cancelled")
                {
                    var staffBusy = await _db.Appointments.AnyAsync(
                        a => a.Id != id
                             && a.StaffId == request.StaffId.Value
                             && a.AppointmentDate == appointment.AppointmentDate
                             && a.TimeSlot == appointment.TimeSlot
                             && ActiveStatuses.Contains(a.Status),
                        cancellationToken);

                    if (staffBusy)
                    {
                        return ErrorMessage(StatusCodes.Status409Conflict, "Nhân viên đã có lịch hẹn khác trong khung giờ này.");
                    }
                }

                appointment.StaffId = request.StaffId.Value;
            }

            if (request.StaffNotes is not null)
            {
                appointment.StaffNotes = string.IsNullOrWhiteSpace(request.StaffNotes) ? null : request.StaffNotes.Trim();
            }

            appointment.Status = request.Status;
            appointment.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Module Hóa đơn: lịch hẹn hoàn thành thì tự sinh hóa đơn chờ thanh toán
        if (appointment.Status == "Completed")
        {
            await _invoiceService.CreateForAppointmentAsync(appointment.Id, cancellationToken);
        }

        var updated = await AppointmentWithIncludes()
            .FirstAsync(a => a.Id == id, cancellationToken);

        return Ok(DtoMapper.ToAppointmentDto(updated));
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var appointment = await _db.Appointments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        if (!IsAdmin())
        {
            if (appointment.CustomerId != GetCurrentUserId())
            {
                return ErrorMessage(StatusCodes.Status403Forbidden, "Bạn không có quyền xóa lịch hẹn này.");
            }

            if (appointment.Status is not ("Pending" or "Cancelled"))
            {
                return ErrorMessage(StatusCodes.Status400BadRequest, "Khách hàng chỉ có thể xóa lịch hẹn ở trạng thái Pending hoặc Cancelled.");
            }
        }

        var isReferenced = await _db.HealthRecords.AnyAsync(h => h.AppointmentId == id, cancellationToken)
            || await _db.Reviews.AnyAsync(r => r.AppointmentId == id, cancellationToken)
            || await _db.Invoices.AnyAsync(i => i.AppointmentId == id, cancellationToken);

        if (isReferenced)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Không thể xóa lịch hẹn đã có hồ sơ sức khỏe, đánh giá hoặc hóa đơn liên kết.");
        }

        _db.Appointments.Remove(appointment);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<Appointment> AppointmentWithIncludes() =>
        _db.Appointments
            .AsNoTracking()
            .Include(a => a.Customer)
            .Include(a => a.Pet)
            .Include(a => a.Staff)
            .Include(a => a.Review)
            .Include(a => a.Items)
                .ThenInclude(i => i.Service);

    private Task<bool> IsValidActiveStaffAsync(int staffId, CancellationToken cancellationToken) =>
        _db.Users.AnyAsync(
            u => u.Id == staffId && u.IsActive && (u.Role == "Staff" || u.Role == "Admin"),
            cancellationToken);

    private async Task<(List<AppointmentItem> Items, decimal TotalPrice, int TotalDuration, string? Error)>
        BuildAppointmentItemsAsync(IReadOnlyList<int> serviceIds, CancellationToken cancellationToken)
    {
        if (serviceIds.Count == 0)
        {
            return ([], 0m, 0, "Vui lòng chọn ít nhất 1 dịch vụ.");
        }

        var distinctIds = serviceIds.Distinct().ToList();
        var services = await _db.Services
            .AsNoTracking()
            .Where(s => distinctIds.Contains(s.Id) && s.IsActive)
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        if (services.Count != distinctIds.Count)
        {
            return ([], 0m, 0, "Một hoặc nhiều dịch vụ không tồn tại hoặc đã ngừng cung cấp.");
        }

        var items = serviceIds
            .GroupBy(id => id)
            .Select(g =>
            {
                var svc = services[g.Key];
                return new AppointmentItem
                {
                    ServiceId = svc.Id,
                    Quantity = g.Count(),
                    UnitPrice = svc.Price,
                    DurationMinutes = svc.DurationMinutes
                };
            })
            .ToList();

        var totalPrice = items.Sum(i => i.UnitPrice * i.Quantity);
        var totalDuration = items.Sum(i => i.DurationMinutes * i.Quantity);
        return (items, totalPrice, totalDuration, null);
    }

    private async Task<string?> CheckDoubleBookingConflictAsync(
        int petId,
        int? staffId,
        DateOnly date,
        string timeSlot,
        int? excludeAppointmentId,
        CancellationToken cancellationToken)
    {
        var petConflict = await _db.Appointments.AnyAsync(
            a => (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value)
                 && a.PetId == petId
                 && a.AppointmentDate == date
                 && a.TimeSlot == timeSlot
                 && ActiveStatuses.Contains(a.Status),
            cancellationToken);

        if (petConflict)
        {
            return "Thú cưng này đã có lịch hẹn khác trong khung giờ đã chọn.";
        }

        if (staffId.HasValue)
        {
            var staffConflict = await _db.Appointments.AnyAsync(
                a => (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value)
                     && a.StaffId == staffId.Value
                     && a.AppointmentDate == date
                     && a.TimeSlot == timeSlot
                     && ActiveStatuses.Contains(a.Status),
                cancellationToken);

            if (staffConflict)
            {
                return "Nhân viên đã có lịch hẹn trong khung giờ đã chọn.";
            }
        }

        return null;
    }

    private async Task<string> GenerateBookingCodeAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var prefix = $"PC-{date:yyyyMMdd}-";
        var existingCodes = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.BookingCode.StartsWith(prefix))
            .Select(a => a.BookingCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in existingCodes)
        {
            if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out var seq) && seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        var nextSeq = maxSeq + 1;
        return $"{prefix}{nextSeq:D3}";
    }
}
