using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Api.Models;

public class Appointment
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string BookingCode { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int PetId { get; set; }

    public int? StaffId { get; set; }

    public DateOnly AppointmentDate { get; set; }

    [Required, MaxLength(10)]
    public string TimeSlot { get; set; } = string.Empty; // 08:30 .. 16:30

    public int TotalDurationMinutes { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal TotalPrice { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Pending"; // Pending | Confirmed | InProgress | Completed | Cancelled

    [MaxLength(500)]
    public string? CustomerNotes { get; set; }

    [MaxLength(500)]
    public string? StaffNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User? Customer { get; set; }
    public Pet? Pet { get; set; }
    public User? Staff { get; set; }
    public ICollection<AppointmentItem> Items { get; set; } = new List<AppointmentItem>();
    public ICollection<HealthRecord> HealthRecords { get; set; } = new List<HealthRecord>();
    public Review? Review { get; set; }
}
