using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

public class PetRoomDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsBookedToday { get; set; }
}

public class CreatePetRoomRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã phòng."), MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng."), MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, RegularExpression("^(Chó nhỏ|Chó lớn|Mèo)$", ErrorMessage = "Loại phòng phải là Chó nhỏ, Chó lớn hoặc Mèo.")]
    public string RoomType { get; set; } = "Chó nhỏ";

    [Range(1000, 100000000, ErrorMessage = "Giá mỗi đêm không hợp lệ.")]
    public decimal PricePerNight { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    [Required, RegularExpression("^(Available|Maintenance)$", ErrorMessage = "Trạng thái phòng không hợp lệ.")]
    public string Status { get; set; } = "Available";

    public bool IsActive { get; set; } = true;
}

public class BoardingDto
{
    public int Id { get; set; }
    public string BoardingCode { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public int RoomId { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string RoomName { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Nights { get; set; }
    public decimal PricePerNight { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CustomerNotes { get; set; }
    public string? StaffNotes { get; set; }
    public DateTime? ActualCheckInAt { get; set; }
    public DateTime? ActualCheckOutAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateBoardingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thú cưng.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phòng.")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày nhận phòng.")]
    public DateOnly CheckInDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày trả phòng.")]
    public DateOnly CheckOutDate { get; set; }

    [MaxLength(500)]
    public string? CustomerNotes { get; set; }
}

public class UpdateBoardingStatusRequest
{
    [Required, RegularExpression("^(Confirmed|CheckedIn|CheckedOut|Cancelled)$", ErrorMessage = "Trạng thái không hợp lệ.")]
    public string Status { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? StaffNotes { get; set; }
}
