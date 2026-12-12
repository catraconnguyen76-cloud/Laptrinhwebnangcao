using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Api.DTOs;

public class InvoiceDto
{
    public int Id { get; set; }
    public string InvoiceCode { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty; // Appointment | Boarding
    public int? AppointmentId { get; set; }
    public int? BoardingId { get; set; }
    public string SourceCode { get; set; } = string.Empty; // Mã lịch hẹn PC-... hoặc mã lưu trú BD-...
    public string PetName { get; set; } = string.Empty;
    public DateOnly ServiceDate { get; set; } // Ngày hẹn hoặc ngày trả phòng
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public DateTime? PaidAt { get; set; }
    public int? CollectedByStaffId { get; set; }
    public string? CollectedByStaffName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class InvoiceDetailDto : InvoiceDto
{
    public string PetSpecies { get; set; } = string.Empty;
    public string? StaffName { get; set; } // Nhân viên phụ trách lịch hẹn
    public IReadOnlyList<InvoiceLineDto> Lines { get; set; } = Array.Empty<InvoiceLineDto>();
}

public class InvoiceLineDto
{
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}

public class PayInvoiceRequest
{
    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán."),
     RegularExpression("^(Cash|Transfer)$", ErrorMessage = "Phương thức thanh toán phải là Cash (tiền mặt) hoặc Transfer (chuyển khoản).")]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Notes { get; set; }
}

public class CancelInvoiceRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do hủy hóa đơn."), MaxLength(500, ErrorMessage = "Lý do hủy tối đa 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;
}
