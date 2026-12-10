using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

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
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thú cưng.")]
    public int PetId { get; set; }

    public int? AppointmentId { get; set; }

    [Required, RegularExpression("^(Vaccination|Checkup|GroomingNote|Deworming)$", ErrorMessage = "Loại hồ sơ không hợp lệ.")]
    public string RecordType { get; set; } = "Checkup";

    [Required(ErrorMessage = "Tiêu đề không được để trống."), MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Diagnosis { get; set; }

    [MaxLength(1000)]
    public string? Treatment { get; set; }

    [Range(0.1, 200, ErrorMessage = "Cân nặng từ 0.1 đến 200 kg.")]
    public decimal? WeightKg { get; set; }

    public DateOnly? NextDueDate { get; set; }
}

public class UpdateHealthRecordRequest
{
    [Required, RegularExpression("^(Vaccination|Checkup|GroomingNote|Deworming)$", ErrorMessage = "Loại hồ sơ không hợp lệ.")]
    public string RecordType { get; set; } = "Checkup";

    [Required(ErrorMessage = "Tiêu đề không được để trống."), MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Diagnosis { get; set; }

    [MaxLength(1000)]
    public string? Treatment { get; set; }

    [Range(0.1, 200, ErrorMessage = "Cân nặng từ 0.1 đến 200 kg.")]
    public decimal? WeightKg { get; set; }

    public DateOnly? NextDueDate { get; set; }
}
