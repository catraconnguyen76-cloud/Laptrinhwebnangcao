using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Api.Models;

public class Service
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18,0)")]
    public decimal Price { get; set; }

    public int DurationMinutes { get; set; }

    [Required, MaxLength(20)]
    public string PetTypeTarget { get; set; } = "All"; // All | Dog | Cat

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsFeatured { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ServiceCategory? Category { get; set; }
    public ICollection<AppointmentItem> AppointmentItems { get; set; } = new List<AppointmentItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
