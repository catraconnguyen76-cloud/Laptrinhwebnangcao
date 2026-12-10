using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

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
    [Range(1, int.MaxValue, ErrorMessage = "Lịch hẹn không hợp lệ.")]
    public int AppointmentId { get; set; }

    public int? ServiceId { get; set; }

    [Range(1, 5, ErrorMessage = "Đánh giá từ 1 đến 5 sao.")]
    public int Rating { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }
}
