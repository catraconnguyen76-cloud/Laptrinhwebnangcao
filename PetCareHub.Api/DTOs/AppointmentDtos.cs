using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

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
    public IReadOnlyList<string> ServiceNames { get; set; } = Array.Empty<string>();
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
    public IReadOnlyList<AppointmentItemDto> Items { get; set; } = Array.Empty<AppointmentItemDto>();
}

public class AvailableSlotDto
{
    public string TimeSlot { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public int BookedCount { get; set; }
}

public class CreateAppointmentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thú cưng.")]
    public int PetId { get; set; }

    public int? StaffId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày hẹn.")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn khung giờ."), MaxLength(10)]
    public string TimeSlot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ít nhất 1 dịch vụ."), MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất 1 dịch vụ.")]
    public List<int> ServiceIds { get; set; } = new();

    [MaxLength(500)]
    public string? CustomerNotes { get; set; }
}

public class UpdateAppointmentRequest
{
    public int? StaffId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày hẹn.")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn khung giờ."), MaxLength(10)]
    public string TimeSlot { get; set; } = string.Empty;

    public List<int>? ServiceIds { get; set; }

    [MaxLength(500)]
    public string? CustomerNotes { get; set; }
}

public class UpdateAppointmentStatusRequest
{
    [Required, RegularExpression("^(Pending|Confirmed|InProgress|Completed|Cancelled)$", ErrorMessage = "Trạng thái không hợp lệ.")]
    public string Status { get; set; } = string.Empty;

    public int? StaffId { get; set; }

    [MaxLength(500)]
    public string? StaffNotes { get; set; }
}
