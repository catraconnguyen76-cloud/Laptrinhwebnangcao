using PetCareHub.AppWeb.Models;

namespace PetCareHub.AppWeb.Services;

// Phần mở rộng của PetCareApiClient cho module Thanh toán / Hóa đơn
public partial class PetCareApiClient
{
    public Task<ApiResult<PagedResult<InvoiceDto>>> GetInvoicesAsync(
        string? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        return SendAsync<PagedResult<InvoiceDto>>(HttpMethod.Get, "/api/invoices?" + string.Join("&", query));
    }

    public Task<ApiResult<InvoiceDetailDto>> GetInvoiceAsync(int id) =>
        SendAsync<InvoiceDetailDto>(HttpMethod.Get, $"/api/invoices/{id}");

    public Task<ApiResult<InvoiceDetailDto>> PayInvoiceAsync(int id, PayInvoiceRequest req) =>
        SendAsync<InvoiceDetailDto>(HttpMethod.Patch, $"/api/invoices/{id}/pay", req);

    public Task<ApiResult<InvoiceDetailDto>> CancelInvoiceAsync(int id, CancelInvoiceRequest req) =>
        SendAsync<InvoiceDetailDto>(HttpMethod.Patch, $"/api/invoices/{id}/cancel", req);
}
