using System.ComponentModel.DataAnnotations;

namespace PetCareHub.AppWeb.Models;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}

public class ApiMessageResponse
{
    public string Message { get; set; } = string.Empty;
}

public class HealthStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string Database { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class RegisterRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống."), MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống."), EmailAddress(ErrorMessage = "Email không hợp lệ."), MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Mật khẩu không được để trống."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự."), MaxLength(100)]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Email không được để trống."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    public string Password { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống."), MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    [MaxLength(200)]
    public string? Specialization { get; set; }
}

public class UserProfileDto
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
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserProfileDto User { get; set; } = new();
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int ServiceCount { get; set; }
}

public class CreateCategoryRequest
{
    [Required(ErrorMessage = "Tên danh mục không được để trống."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Description { get; set; }
    public string? IconName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ServiceDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string PetTypeTarget { get; set; } = "All";
    public string? ImageUrl { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ServiceDetailDto : ServiceDto
{
    public List<ReviewDto> RecentReviews { get; set; } = new();
}

public class CreateServiceRequest
{
    public int CategoryId { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string PetTypeTarget { get; set; } = "All";
    public string? ImageUrl { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
}

public class PetDto
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Color { get; set; }
    public string? MedicalNotes { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PetDetailDto : PetDto
{
    public List<HealthRecordDto> HealthRecords { get; set; } = new();
    public List<AppointmentSummaryDto> RecentAppointments { get; set; } = new();
}

public class CreatePetRequest
{
    [Required(ErrorMessage = "Tên thú cưng không được để trống."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Loài không được để trống."), MaxLength(50)]
    public string Species { get; set; } = "Chó";
    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Color { get; set; }
    public string? MedicalNotes { get; set; }
    public string? AvatarUrl { get; set; }
    public int? OwnerId { get; set; }
}

public class UpdatePetRequest
{
    [Required(ErrorMessage = "Tên thú cưng không được để trống."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Loài không được để trống."), MaxLength(50)]
    public string Species { get; set; } = "Chó";
    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Color { get; set; }
    public string? MedicalNotes { get; set; }
    public string? AvatarUrl { get; set; }
    public bool? IsActive { get; set; }
}

public class AppointmentItemDto
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int DurationMinutes { get; set; }
}

public class AppointmentSummaryDto
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public int TotalDurationMinutes { get; set; }
    public string? StaffName { get; set; }
    public List<string> ServiceNames { get; set; } = new();
}

public class AppointmentDto
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public int? StaffId { get; set; }
    public string? StaffName { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public int TotalDurationMinutes { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CustomerNotes { get; set; }
    public string? StaffNotes { get; set; }
    public bool HasReview { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<AppointmentItemDto> Items { get; set; } = new();
}

public class AvailableSlotDto
{
    public string TimeSlot { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public int BookedCount { get; set; }
}

public class CreateAppointmentRequest
{
    public int PetId { get; set; }
    public int? StaffId { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public List<int> ServiceIds { get; set; } = new();
    public string? CustomerNotes { get; set; }
}

public class UpdateAppointmentRequest
{
    public int? StaffId { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public List<int>? ServiceIds { get; set; }
    public string? CustomerNotes { get; set; }
}

public class UpdateAppointmentStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public int? StaffId { get; set; }
    public string? StaffNotes { get; set; }
}

public class HealthRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public int? StaffId { get; set; }
    public string? StaffName { get; set; }
    public string RecordType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
    public decimal? WeightKg { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class CreateHealthRecordRequest
{
    public int PetId { get; set; }
    public int? AppointmentId { get; set; }
    public string RecordType { get; set; } = "Checkup";
    [Required]
    public string Title { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
    public decimal? WeightKg { get; set; }
    public DateOnly? NextDueDate { get; set; }
}

public class UpdateHealthRecordRequest
{
    public string RecordType { get; set; } = "Checkup";
    [Required]
    public string Title { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? Treatment { get; set; }
    public decimal? WeightKg { get; set; }
    public DateOnly? NextDueDate { get; set; }
}

public class ReviewDto
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateReviewRequest
{
    public int AppointmentId { get; set; }
    public int? ServiceId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}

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
    public string Role { get; set; } = string.Empty;
    public bool? IsActive { get; set; }
    public string? Specialization { get; set; }
}

public class DashboardSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public int TodayAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public int TotalPets { get; set; }
    public int TotalCustomers { get; set; }
    public double AverageRating { get; set; }
    public decimal CollectedRevenue { get; set; }
    public int OccupiedRooms { get; set; }
    public List<StatusCountDto> StatusBreakdown { get; set; } = new();
    public List<TopServiceDto> TopServices { get; set; } = new();
    public List<DailyRevenueDto> RevenueByDay { get; set; } = new();
    public List<HealthRecordDto> UpcomingReminders { get; set; } = new();
    public List<AppointmentDto> RecentAppointments { get; set; } = new();
}

public class StatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TopServiceDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class DailyRevenueDto
{
    public DateOnly Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int AppointmentCount { get; set; }
}
