using System.ComponentModel.DataAnnotations;

namespace PetCareHub.AppWeb.Models;

public class HomeViewModel
{
    public List<CategoryDto> Categories { get; set; } = new();
    public List<ServiceDto> FeaturedServices { get; set; } = new();
    public List<StaffSummaryDto> StaffMembers { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
    public List<PetRoomDto> Rooms { get; set; } = new();
    public List<ServiceDto> AllServices { get; set; } = new();
    public int TotalServicesCount { get; set; }
    public bool ApiHealthy { get; set; }
    public string ApiBaseUrl { get; set; } = "http://localhost:5201";
}

public class ServicesIndexViewModel
{
    public List<CategoryDto> Categories { get; set; } = new();
    public PagedResult<ServiceDto> Services { get; set; } = new();
    public int? CategoryId { get; set; }
    public string? PetType { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
}

public class ServiceDetailsViewModel
{
    public ServiceDetailDto Service { get; set; } = new();
    public List<ServiceDto> RelatedServices { get; set; } = new();
}

public class CreateBookingViewModel
{
    public List<PetDto> Pets { get; set; } = new();
    public List<ServiceDto> Services { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<StaffSummaryDto> StaffMembers { get; set; } = new();
    public int? PreselectedServiceId { get; set; }
    public int? PreselectedPetId { get; set; }
    public string DefaultDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1)).ToString("yyyy-MM-dd");
    public string ApiBaseUrl { get; set; } = "http://localhost:5201";
}

public class BookingsIndexViewModel
{
    public PagedResult<AppointmentDto> Appointments { get; set; } = new();
    public List<StaffSummaryDto> StaffMembers { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public class PetsIndexViewModel
{
    public List<PetDto> Pets { get; set; } = new();
    public string? SpeciesFilter { get; set; }
    public string? Search { get; set; }
}

public class PetDetailsViewModel
{
    public PetDetailDto Pet { get; set; } = new();
    public MlRecommendResponse? AiRecommendations { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Họ tên không được để trống."), MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Mật khẩu không được để trống."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ProfileViewModel
{
    public UserProfileDto Profile { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public DashboardSummaryDto Summary { get; set; } = new();
}

public class AdminAppointmentsViewModel
{
    public PagedResult<AppointmentDto> Appointments { get; set; } = new();
    public List<StaffSummaryDto> StaffMembers { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? Search { get; set; }
    public string? DateFilter { get; set; }
    public int Page { get; set; } = 1;
}

public class AdminServicesViewModel
{
    public List<CategoryDto> Categories { get; set; } = new();
    public PagedResult<ServiceDto> Services { get; set; } = new();
}

public class AdminHealthRecordsViewModel
{
    public List<HealthRecordDto> Records { get; set; } = new();
    public List<PetDto> Pets { get; set; } = new();
    public int? PetId { get; set; }
    public string? RecordType { get; set; }
    public bool UpcomingOnly { get; set; }
}

public class AdminUsersViewModel
{
    public List<UserListDto> Users { get; set; } = new();
    public string? RoleFilter { get; set; }
    public string? Search { get; set; }
}

public class AdminAiInsightsViewModel
{
    public MlStatusResponse? Status { get; set; }
    public List<PetDto> Pets { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

public static class UiHelpers
{
    public static string FormatVnd(decimal amount) => $"{amount:N0}đ".Replace(",", ".");

    public static string StatusLabel(string status) => status switch
    {
        "Pending" => "Chờ xác nhận",
        "Confirmed" => "Đã xác nhận",
        "InProgress" => "Đang thực hiện",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public static string StatusBadgeClass(string status) => status switch
    {
        "Pending" => "pch-badge-warning",
        "Confirmed" => "pch-badge-info",
        "InProgress" => "pch-badge-primary",
        "Completed" => "pch-badge-secondary",
        "Cancelled" => "pch-badge-danger",
        _ => "pch-badge-muted"
    };

    public static string PetTypeLabel(string petType) => petType switch
    {
        "Dog" => "Dành cho Chó",
        "Cat" => "Dành cho Mèo",
        "All" => "Chó & Mèo",
        _ => petType
    };

    public static string RecordTypeLabel(string recordType) => recordType switch
    {
        "Vaccination" => "Tiêm phòng",
        "Checkup" => "Khám tổng quát",
        "GroomingNote" => "Ghi chú Grooming",
        "Deworming" => "Tẩy giun / Ký sinh",
        _ => recordType
    };

    public static string PetAvatar(string? species, string? avatarUrl)
    {
        if (!string.IsNullOrWhiteSpace(avatarUrl)) return avatarUrl;
        return species switch
        {
            "Mèo" => "/images/pet-cat.jpg",
            "Chó" => "/images/pet-dog.jpg",
            _ => "/images/pet-other.jpg"
        };
    }

    public static string RoleLabel(string role) => role switch
    {
        "Admin" => "Quản trị viên",
        "Staff" => "Nhân viên / Bác sĩ",
        "Customer" => "Khách hàng",
        _ => role
    };

    public static string FormatPercent(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return "0.0%";
        var pct = value <= 1.0 ? value * 100.0 : value;
        return $"{pct:0.0}%";
    }

    public static double ToPercentNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return 0.0;
        var pct = value <= 1.0 ? value * 100.0 : value;
        return Math.Clamp(pct, 0.0, 100.0);
    }
}
