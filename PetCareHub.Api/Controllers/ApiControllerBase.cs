using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.DTOs;

namespace PetCareHub.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int? TryGetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }

    protected int GetCurrentUserId()
        => TryGetCurrentUserId() ?? throw new UnauthorizedAccessException("Missing authenticated user identifier.");

    protected string GetCurrentUserRole()
        => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    protected bool IsAdmin()
        => string.Equals(GetCurrentUserRole(), "Admin", StringComparison.OrdinalIgnoreCase);

    protected bool IsStaffOrAdmin()
    {
        var role = GetCurrentUserRole();
        return string.Equals(role, "Staff", StringComparison.OrdinalIgnoreCase)
            || string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
    }

    protected ObjectResult ErrorMessage(int statusCode, string message)
        => StatusCode(statusCode, new ApiMessageResponse { Message = message });
}
