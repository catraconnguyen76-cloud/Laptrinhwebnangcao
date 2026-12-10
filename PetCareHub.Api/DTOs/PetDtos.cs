using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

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
    public IReadOnlyList<HealthRecordDto> HealthRecords { get; set; } = Array.Empty<HealthRecordDto>();
    public IReadOnlyList<AppointmentSummaryDto> RecentAppointments { get; set; } = Array.Empty<AppointmentSummaryDto>();
}

public class CreatePetRequest
{
    [Required(ErrorMessage = "Tên thú cưng không được để trống."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Loài không được để trống."), MaxLength(50)]
    public string Species { get; set; } = "Chó";

    [MaxLength(100)]
    public string? Breed { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    [Range(0.1, 200, ErrorMessage = "Cân nặng từ 0.1 đến 200 kg.")]
    public decimal? WeightKg { get; set; }

    [MaxLength(50)]
    public string? Color { get; set; }

    [MaxLength(1000)]
    public string? MedicalNotes { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    public int? OwnerId { get; set; }
}

public class UpdatePetRequest
{
    [Required(ErrorMessage = "Tên thú cưng không được để trống."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Loài không được để trống."), MaxLength(50)]
    public string Species { get; set; } = "Chó";

    [MaxLength(100)]
    public string? Breed { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    [Range(0.1, 200, ErrorMessage = "Cân nặng từ 0.1 đến 200 kg.")]
    public decimal? WeightKg { get; set; }

    [MaxLength(50)]
    public string? Color { get; set; }

    [MaxLength(1000)]
    public string? MedicalNotes { get; set; }

    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    public bool? IsActive { get; set; }
}
