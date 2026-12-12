namespace PetCareHub.AppWeb.Models;

// ===== DTO nhận/gửi từ API Khách sạn thú cưng =====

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
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string RoomType { get; set; } = "Chó nhỏ";
    public decimal PricePerNight { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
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
}

public class CreateBoardingRequest
{
    public int PetId { get; set; }
    public int RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public string? CustomerNotes { get; set; }
}

public class UpdateBoardingStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? StaffNotes { get; set; }
}

// ===== ViewModel =====

public class HotelIndexViewModel
{
    public List<PetRoomDto> Rooms { get; set; } = new();
    public List<PetDto> Pets { get; set; } = new();
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public int? PetId { get; set; }
    public bool IsSearch { get; set; }
    public bool IsLoggedIn { get; set; }
    public int Nights => Math.Max(1, CheckOut.DayNumber - CheckIn.DayNumber);
}

public class MyBoardingsViewModel
{
    public PagedResult<BoardingDto> Boardings { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int Page { get; set; } = 1;
}

public class AdminBoardingsViewModel
{
    public PagedResult<BoardingDto> Boardings { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public class AdminRoomsViewModel
{
    public List<PetRoomDto> Rooms { get; set; } = new();
}

public static class HotelUi
{
    public static readonly string[] RoomTypes = ["Chó nhỏ", "Chó lớn", "Mèo"];

    public static string BoardingStatusLabel(string status) => status switch
    {
        "Pending" => "Chờ xác nhận",
        "Confirmed" => "Đã xác nhận",
        "CheckedIn" => "Đang lưu trú",
        "CheckedOut" => "Đã trả phòng",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public static string BoardingStatusBadge(string status) => status switch
    {
        "Pending" => "pch-badge-warning",
        "Confirmed" => "pch-badge-info",
        "CheckedIn" => "pch-badge-primary",
        "CheckedOut" => "pch-badge-secondary",
        "Cancelled" => "pch-badge-danger",
        _ => "pch-badge-muted"
    };

    public static string RoomStatusLabel(string status) => status switch
    {
        "Available" => "Sẵn sàng",
        "Maintenance" => "Bảo trì",
        _ => status
    };
}
