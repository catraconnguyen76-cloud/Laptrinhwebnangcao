using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Api.Models;

public class Pet
{
    public int Id { get; set; }

    public int OwnerId { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Species { get; set; } = "Chó"; // Chó | Mèo | Khác

    [MaxLength(100)]
    public string? Breed { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; } // Đực | Cái

    public DateOnly? BirthDate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? WeightKg { get; set; }

    [MaxLength(50)]
    public string? Color { get; set; }

    [MaxLength(1000)]
    public string? MedicalNotes { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? Owner { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<HealthRecord> HealthRecords { get; set; } = new List<HealthRecord>();
}
