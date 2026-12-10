using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Api.Models;

public class HealthRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public int? AppointmentId { get; set; }

    public int? StaffId { get; set; }

    [Required, MaxLength(30)]
    public string RecordType { get; set; } = "Checkup"; // Vaccination | Checkup | GroomingNote | Deworming

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Diagnosis { get; set; }

    [MaxLength(1000)]
    public string? Treatment { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? WeightKg { get; set; }

    public DateOnly? NextDueDate { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public Pet? Pet { get; set; }
    public Appointment? Appointment { get; set; }
    public User? Staff { get; set; }
}
