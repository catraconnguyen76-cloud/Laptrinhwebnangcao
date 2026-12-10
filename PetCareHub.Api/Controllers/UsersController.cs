using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;

namespace PetCareHub.Api.Controllers;

[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly PetCareDbContext _db;

    public UsersController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet("staff")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<StaffSummaryDto>>> GetStaff(CancellationToken cancellationToken)
    {
        var staff = await _db.Users
            .AsNoTracking()
            .Where(u => u.Role == "Staff" && u.IsActive)
            .OrderBy(u => u.Id)
            .Select(u => new StaffSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                AvatarUrl = u.AvatarUrl,
                Specialization = u.Specialization
            })
            .ToListAsync(cancellationToken);

        return Ok(staff);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<UserListDto>>> GetAll(
        [FromQuery] string? role,
        [FromQuery] string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(role))
        {
            var trimmedRole = role.Trim();
            query = query.Where(u => u.Role == trimmedRole);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.Email.Contains(term) ||
                (u.Phone != null && u.Phone.Contains(term)));
        }

        var users = await query
            .OrderBy(u => u.Id)
            .Select(u => new UserListDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role,
                AvatarUrl = u.AvatarUrl,
                Specialization = u.Specialization,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                PetCount = u.Pets.Count,
                AppointmentCount = u.CustomerAppointments.Count + u.StaffAppointments.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserListDto>> UpdateRole(
        int id,
        [FromBody] UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy người dùng.");
        }

        user.Role = request.Role;
        if (request.IsActive.HasValue)
        {
            user.IsActive = request.IsActive.Value;
        }

        if (request.Specialization is not null)
        {
            user.Specialization = string.IsNullOrWhiteSpace(request.Specialization)
                ? null
                : request.Specialization.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);

        var petCount = await _db.Pets.CountAsync(p => p.OwnerId == id, cancellationToken);
        var appointmentCount = await _db.Appointments.CountAsync(
            a => a.CustomerId == id || a.StaffId == id,
            cancellationToken);

        return Ok(new UserListDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            AvatarUrl = user.AvatarUrl,
            Specialization = user.Specialization,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            PetCount = petCount,
            AppointmentCount = appointmentCount
        });
    }
}
