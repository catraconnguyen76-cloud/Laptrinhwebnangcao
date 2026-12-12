namespace PetCareHub.Api.Models;

/// <summary>
/// Hóa đơn thanh toán. Mỗi hóa đơn gắn với đúng 1 nguồn: lịch hẹn hoặc lượt lưu trú.
/// </summary>
public class Invoice
{
    public int Id { get; set; }
    public string InvoiceCode { get; set; } = string.Empty; // HD-YYYYMMDD-XXX theo ngày tạo
    public int CustomerId { get; set; }
    public int? AppointmentId { get; set; }
    public int? BoardingId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Unpaid"; // Unpaid | Paid | Cancelled
    public string? PaymentMethod { get; set; } // Cash | Transfer (chỉ có khi đã thu tiền)
    public DateTime? PaidAt { get; set; }
    public int? CollectedByStaffId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User? Customer { get; set; }
    public Appointment? Appointment { get; set; }
    public Boarding? Boarding { get; set; }
    public User? CollectedByStaff { get; set; }
}
