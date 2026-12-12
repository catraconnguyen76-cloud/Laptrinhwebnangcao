namespace PetCareHub.Api.Models;

public class PetRoom
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string RoomType { get; set; } = "Chó nhỏ"; // Chó nhỏ | Chó lớn | Mèo
    public decimal PricePerNight { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string Status { get; set; } = "Available"; // Available | Maintenance
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Boarding> Boardings { get; set; } = new List<Boarding>();
}
