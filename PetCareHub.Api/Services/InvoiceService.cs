using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Repositories;

namespace PetCareHub.Api.Services;

/// <summary>
/// Lớp nghiệp vụ Thanh toán / Hóa đơn: tự sinh hóa đơn từ lịch hẹn và lượt lưu trú,
/// xác nhận thu tiền, hủy hóa đơn. Truy cập dữ liệu hoàn toàn qua Repository.
/// </summary>
public class InvoiceService : IInvoiceService
{
    public static readonly string[] PaymentMethods = ["Cash", "Transfer"];
    private const int MaxCreateAttempts = 3;

    private readonly IInvoiceRepository _invoices;

    public InvoiceService(IInvoiceRepository invoices)
    {
        _invoices = invoices;
    }

    // ===================== TRA CỨU =====================

    public async Task<PagedResult<InvoiceDto>> GetInvoicesAsync(
        int userId, bool isStaff, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Khách hàng chỉ thấy hóa đơn của mình
        var (items, total) = await _invoices.GetPagedAsync(
            isStaff ? null : userId, status, search, page, pageSize, cancellationToken);

        return new PagedResult<InvoiceDto>
        {
            Items = items.Select(i => FillInvoiceDto(new InvoiceDto(), i)).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<ServiceResult<InvoiceDetailDto>> GetInvoiceByIdAsync(int id, int userId, bool isStaff, CancellationToken cancellationToken)
    {
        var invoice = await _invoices.GetDetailAsync(id, cancellationToken);
        if (invoice is null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy hóa đơn.");
        }

        if (!isStaff && invoice.CustomerId != userId)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status403Forbidden, "Bạn không có quyền xem hóa đơn này.");
        }

        return ServiceResult<InvoiceDetailDto>.Ok(ToDetailDto(invoice));
    }

    // ===================== THU TIỀN / HỦY =====================

    public async Task<ServiceResult<InvoiceDetailDto>> PayAsync(int id, PayInvoiceRequest request, int staffId, CancellationToken cancellationToken)
    {
        var invoice = await _invoices.GetByIdAsync(id, cancellationToken);
        if (invoice is null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy hóa đơn.");
        }

        var stateError = invoice.Status switch
        {
            "Paid" => $"Hóa đơn {invoice.InvoiceCode} đã được thanh toán, không thể thu tiền lại.",
            "Cancelled" => $"Hóa đơn {invoice.InvoiceCode} đã bị hủy, không thể thu tiền.",
            _ => null
        };
        if (stateError is not null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest, stateError);
        }

        if (!PaymentMethods.Contains(request.PaymentMethod))
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest,
                "Phương thức thanh toán phải là Cash (tiền mặt) hoặc Transfer (chuyển khoản).");
        }

        var now = DateTime.UtcNow;
        invoice.Status = "Paid";
        invoice.PaymentMethod = request.PaymentMethod;
        invoice.PaidAt = now;
        invoice.CollectedByStaffId = staffId;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            invoice.Notes = request.Notes.Trim();
        }
        invoice.UpdatedAt = now;

        await _invoices.SaveChangesAsync(cancellationToken);

        var updated = await _invoices.GetDetailAsync(id, cancellationToken);
        return ServiceResult<InvoiceDetailDto>.Ok(ToDetailDto(updated!));
    }

    public async Task<ServiceResult<InvoiceDetailDto>> CancelAsync(int id, CancelInvoiceRequest request, CancellationToken cancellationToken)
    {
        var invoice = await _invoices.GetByIdAsync(id, cancellationToken);
        if (invoice is null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy hóa đơn.");
        }

        var stateError = invoice.Status switch
        {
            "Paid" => $"Hóa đơn {invoice.InvoiceCode} đã thanh toán, không thể hủy.",
            "Cancelled" => $"Hóa đơn {invoice.InvoiceCode} đã được hủy trước đó.",
            _ => null
        };
        if (stateError is not null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest, stateError);
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest, "Vui lòng nhập lý do hủy hóa đơn.");
        }

        invoice.Status = "Cancelled";
        invoice.Notes = request.Reason.Trim();
        invoice.UpdatedAt = DateTime.UtcNow;

        await _invoices.SaveChangesAsync(cancellationToken);

        var updated = await _invoices.GetDetailAsync(id, cancellationToken);
        return ServiceResult<InvoiceDetailDto>.Ok(ToDetailDto(updated!));
    }

    // ===================== TỰ SINH HÓA ĐƠN =====================

    public async Task<ServiceResult<InvoiceDetailDto>> CreateForAppointmentAsync(int appointmentId, CancellationToken cancellationToken)
    {
        var appointment = await _invoices.GetAppointmentAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy lịch hẹn.");
        }

        if (appointment.Status != "Completed")
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest,
                "Chỉ lập hóa đơn cho lịch hẹn đã hoàn thành.");
        }

        return await CreateInvoiceAsync(
            appointment.CustomerId,
            appointment.Id,
            null,
            appointment.TotalPrice,
            ct => _invoices.GetByAppointmentIdAsync(appointment.Id, ct),
            cancellationToken);
    }

    public async Task<ServiceResult<InvoiceDetailDto>> CreateForBoardingAsync(int boardingId, CancellationToken cancellationToken)
    {
        var boarding = await _invoices.GetBoardingAsync(boardingId, cancellationToken);
        if (boarding is null)
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy lượt lưu trú.");
        }

        if (boarding.Status != "CheckedOut")
        {
            return ServiceResult<InvoiceDetailDto>.Fail(StatusCodes.Status400BadRequest,
                "Chỉ lập hóa đơn cho lượt lưu trú đã trả phòng.");
        }

        return await CreateInvoiceAsync(
            boarding.CustomerId,
            null,
            boarding.Id,
            boarding.TotalPrice,
            ct => _invoices.GetByBoardingIdAsync(boarding.Id, ct),
            cancellationToken);
    }

    // Mỗi nguồn chỉ có 1 hóa đơn: đã có thì trả lại hóa đơn cũ.
    // Trùng mã do 2 yêu cầu chạy song song thì sinh lại mã và thử lại.
    private async Task<ServiceResult<InvoiceDetailDto>> CreateInvoiceAsync(
        int customerId,
        int? appointmentId,
        int? boardingId,
        decimal totalAmount,
        Func<CancellationToken, Task<Invoice?>> findExisting,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var existing = await findExisting(cancellationToken);
            if (existing is not null)
            {
                var current = await _invoices.GetDetailAsync(existing.Id, cancellationToken);
                return ServiceResult<InvoiceDetailDto>.Ok(ToDetailDto(current!));
            }

            var now = DateTime.UtcNow;
            var invoice = new Invoice
            {
                InvoiceCode = await GenerateInvoiceCodeAsync(DateOnly.FromDateTime(now.ToLocalTime()), cancellationToken),
                CustomerId = customerId,
                AppointmentId = appointmentId,
                BoardingId = boardingId,
                TotalAmount = totalAmount,
                Status = "Unpaid",
                CreatedAt = now,
                UpdatedAt = now
            };

            await _invoices.AddAsync(invoice, cancellationToken);
            try
            {
                await _invoices.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException) when (attempt < MaxCreateAttempts)
            {
                _invoices.Detach(invoice);
                continue;
            }

            var created = await _invoices.GetDetailAsync(invoice.Id, cancellationToken);
            return ServiceResult<InvoiceDetailDto>.Ok(ToDetailDto(created!), StatusCodes.Status201Created);
        }
    }

    private async Task<string> GenerateInvoiceCodeAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var prefix = $"HD-{date:yyyyMMdd}-";
        var codes = await _invoices.GetCodesWithPrefixAsync(prefix, cancellationToken);

        var maxSeq = 0;
        foreach (var code in codes)
        {
            if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out var seq) && seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        return $"{prefix}{maxSeq + 1:D3}";
    }

    // ===================== CHUYỂN ĐỔI DTO =====================

    private static T FillInvoiceDto<T>(T dto, Invoice i) where T : InvoiceDto
    {
        dto.Id = i.Id;
        dto.InvoiceCode = i.InvoiceCode;
        dto.CustomerId = i.CustomerId;
        dto.CustomerName = i.Customer?.FullName ?? string.Empty;
        dto.CustomerPhone = i.Customer?.Phone;
        dto.CustomerEmail = i.Customer?.Email ?? string.Empty;
        dto.AppointmentId = i.AppointmentId;
        dto.BoardingId = i.BoardingId;
        dto.TotalAmount = i.TotalAmount;
        dto.Status = i.Status;
        dto.PaymentMethod = i.PaymentMethod;
        dto.PaidAt = i.PaidAt;
        dto.CollectedByStaffId = i.CollectedByStaffId;
        dto.CollectedByStaffName = i.CollectedByStaff?.FullName;
        dto.Notes = i.Notes;
        dto.CreatedAt = i.CreatedAt;
        dto.UpdatedAt = i.UpdatedAt;

        if (i.Appointment is { } a)
        {
            dto.SourceType = "Appointment";
            dto.SourceCode = a.BookingCode;
            dto.PetName = a.Pet?.Name ?? string.Empty;
            dto.ServiceDate = a.AppointmentDate;
        }
        else if (i.Boarding is { } b)
        {
            dto.SourceType = "Boarding";
            dto.SourceCode = b.BoardingCode;
            dto.PetName = b.Pet?.Name ?? string.Empty;
            dto.ServiceDate = b.CheckOutDate;
        }

        return dto;
    }

    private static InvoiceDetailDto ToDetailDto(Invoice i)
    {
        var dto = FillInvoiceDto(new InvoiceDetailDto(), i);

        if (i.Appointment is { } a)
        {
            dto.PetSpecies = a.Pet?.Species ?? string.Empty;
            dto.StaffName = a.Staff?.FullName;
            dto.Lines = a.Items
                .OrderBy(item => item.Id)
                .Select(item => new InvoiceLineDto
                {
                    Description = item.Service?.Name ?? $"Dịch vụ #{item.ServiceId}",
                    Unit = "lượt",
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Amount = item.UnitPrice * item.Quantity
                })
                .ToList();
        }
        else if (i.Boarding is { } b)
        {
            dto.PetSpecies = b.Pet?.Species ?? string.Empty;
            var roomName = b.Room is null ? "phòng lưu trú" : $"{b.Room.Code} - {b.Room.Name}";
            dto.Lines =
            [
                new InvoiceLineDto
                {
                    Description = $"Lưu trú {roomName} ({b.CheckInDate:dd/MM/yyyy} → {b.CheckOutDate:dd/MM/yyyy})",
                    Unit = "đêm",
                    Quantity = b.Nights,
                    UnitPrice = b.PricePerNight,
                    Amount = b.TotalPrice
                }
            ];
        }

        return dto;
    }
}
