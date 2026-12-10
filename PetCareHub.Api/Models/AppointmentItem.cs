using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Api.Models;

public class AppointmentItem
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public int ServiceId { get; set; }

    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(18,0)")]
    public decimal UnitPrice { get; set; }

    public int DurationMinutes { get; set; }

    public Appointment? Appointment { get; set; }
    public Service? Service { get; set; }
}
