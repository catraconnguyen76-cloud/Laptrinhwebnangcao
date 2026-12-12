using PetCareHub.Api.DTOs;

namespace PetCareHub.Api.Services;

public interface IInvoiceService
{
    // Tra cứu và xử lý hóa đơn
    Task<PagedResult<InvoiceDto>> GetInvoicesAsync(int userId, bool isStaff, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<ServiceResult<InvoiceDetailDto>> GetInvoiceByIdAsync(int id, int userId, bool isStaff, CancellationToken cancellationToken);
    Task<ServiceResult<InvoiceDetailDto>> PayAsync(int id, PayInvoiceRequest request, int staffId, CancellationToken cancellationToken);
    Task<ServiceResult<InvoiceDetailDto>> CancelAsync(int id, CancelInvoiceRequest request, CancellationToken cancellationToken);

    // Tự sinh hóa đơn khi lịch hẹn hoàn thành / lượt lưu trú trả phòng (gọi lại không tạo trùng)
    Task<ServiceResult<InvoiceDetailDto>> CreateForAppointmentAsync(int appointmentId, CancellationToken cancellationToken);
    Task<ServiceResult<InvoiceDetailDto>> CreateForBoardingAsync(int boardingId, CancellationToken cancellationToken);
}
