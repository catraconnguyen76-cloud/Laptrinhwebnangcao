using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

public class StaffSummaryDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Specialization { get; set; }
}

public class UserListDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Specialization { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int PetCount { get; set; }
    public int AppointmentCount { get; set; }
}

public class UpdateUserRoleRequest
{
    [Required, RegularExpression("^(Customer|Staff|Admin)$", ErrorMessage = "Vai trò phải là Customer, Staff hoặc Admin.")]
    public string Role { get; set; } = string.Empty;

    public bool? IsActive { get; set; }

    [MaxLength(200)]
    public string? Specialization { get; set; }
}
