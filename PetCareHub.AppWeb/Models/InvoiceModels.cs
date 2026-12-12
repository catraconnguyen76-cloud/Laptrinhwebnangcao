namespace PetCareHub.AppWeb.Models;

// ===== DTO nhận/gửi từ API Thanh toán / Hóa đơn =====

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
    public string SourceCode { get; set; } = string.Empty;
    public string PetName { get; set; } = string.Empty;
    public DateOnly ServiceDate { get; set; }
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
    public string? StaffName { get; set; }
    public List<InvoiceLineDto> Lines { get; set; } = new();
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
    public string PaymentMethod { get; set; } = "Cash";
    public string? Notes { get; set; }
}

public class CancelInvoiceRequest
{
    public string Reason { get; set; } = string.Empty;
}

// ===== ViewModel =====

public class MyInvoicesViewModel
{
    public PagedResult<InvoiceDto> Invoices { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int Page { get; set; } = 1;
}

public class AdminInvoicesViewModel
{
    public PagedResult<InvoiceDto> Invoices { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public bool IsAdmin { get; set; }
}

public class InvoiceDetailsViewModel
{
    public InvoiceDetailDto Invoice { get; set; } = new();
    public bool IsStaffView { get; set; }
}

public static class InvoiceUi
{
    public static string StatusLabel(string status) => status switch
    {
        "Unpaid" => "Chờ thanh toán",
        "Paid" => "Đã thanh toán",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public static string StatusBadge(string status) => status switch
    {
        "Unpaid" => "pch-badge-warning",
        "Paid" => "pch-badge-secondary",
        "Cancelled" => "pch-badge-danger",
        _ => "pch-badge-muted"
    };

    public static string PaymentMethodLabel(string? method) => method switch
    {
        "Cash" => "Tiền mặt",
        "Transfer" => "Chuyển khoản",
        null or "" => "--",
        _ => method
    };

    public static string SourceLabel(string sourceType) => sourceType switch
    {
        "Appointment" => "Lịch hẹn",
        "Boarding" => "Lưu trú khách sạn",
        _ => sourceType
    };

    // API lưu giờ UTC, hiển thị theo giờ máy chủ AppWeb
    public static string FormatDateTime(DateTime? value)
    {
        if (!value.HasValue) return "--";
        var local = value.Value.Kind == DateTimeKind.Local
            ? value.Value
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc).ToLocalTime();
        return local.ToString("dd/MM/yyyy HH:mm");
    }
}
