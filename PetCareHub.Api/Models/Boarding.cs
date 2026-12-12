namespace PetCareHub.Api.Models;

public class Boarding
{
    public int Id { get; set; }
    public string BoardingCode { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int PetId { get; set; }
    public int RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int Nights { get; set; }
    public decimal PricePerNight { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Pending"; // Pending | Confirmed | CheckedIn | CheckedOut | Cancelled
    public string? CustomerNotes { get; set; }
    public string? StaffNotes { get; set; }
    public DateTime? ActualCheckInAt { get; set; }
    public DateTime? ActualCheckOutAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User? Customer { get; set; }
    public Pet? Pet { get; set; }
    public PetRoom? Room { get; set; }
}
