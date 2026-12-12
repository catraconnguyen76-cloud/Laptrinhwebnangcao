using PetCareHub.Api.Models;

namespace PetCareHub.Api.Repositories;

public interface IInvoiceRepository
{
    Task<(List<Invoice> Items, int TotalCount)> GetPagedAsync(
        int? customerId, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<Invoice?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Invoice?> GetDetailAsync(int id, CancellationToken cancellationToken);
    Task<Invoice?> GetByAppointmentIdAsync(int appointmentId, CancellationToken cancellationToken);
    Task<Invoice?> GetByBoardingIdAsync(int boardingId, CancellationToken cancellationToken);
    Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken cancellationToken);
    Task<Boarding?> GetBoardingAsync(int boardingId, CancellationToken cancellationToken);
    Task<List<string>> GetCodesWithPrefixAsync(string prefix, CancellationToken cancellationToken);
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken);
    void Detach(Invoice invoice);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
