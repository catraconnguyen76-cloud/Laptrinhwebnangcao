using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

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
    public IReadOnlyList<ReviewDto> RecentReviews { get; set; } = Array.Empty<ReviewDto>();
}

public class CreateServiceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Tên dịch vụ không được để trống."), MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, 100000000, ErrorMessage = "Giá dịch vụ không hợp lệ.")]
    public decimal Price { get; set; }

    [Range(10, 1440, ErrorMessage = "Thời lượng từ 10 đến 1440 phút.")]
    public int DurationMinutes { get; set; }

    [Required, RegularExpression("^(All|Dog|Cat)$", ErrorMessage = "Đối tượng phải là All, Dog hoặc Cat.")]
    public string PetTypeTarget { get; set; } = "All";

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsFeatured { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateServiceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Tên dịch vụ không được để trống."), MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, 100000000, ErrorMessage = "Giá dịch vụ không hợp lệ.")]
    public decimal Price { get; set; }

    [Range(10, 1440, ErrorMessage = "Thời lượng từ 10 đến 1440 phút.")]
    public int DurationMinutes { get; set; }

    [Required, RegularExpression("^(All|Dog|Cat)$", ErrorMessage = "Đối tượng phải là All, Dog hoặc Cat.")]
    public string PetTypeTarget { get; set; } = "All";

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsFeatured { get; set; }

    public bool IsActive { get; set; } = true;
}
