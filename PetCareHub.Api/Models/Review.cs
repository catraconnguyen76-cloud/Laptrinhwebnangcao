using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.Models;

public class Review
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public int CustomerId { get; set; }

    public int ServiceId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Appointment? Appointment { get; set; }
    public User? Customer { get; set; }
    public Service? Service { get; set; }
}
