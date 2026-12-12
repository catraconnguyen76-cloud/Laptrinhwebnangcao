using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/dashboard")]
[Authorize(Roles = "Admin,Staff")]
public class DashboardController : ApiControllerBase
{
    private static readonly string[] OrderedStatuses =
        ["Pending", "Confirmed", "InProgress", "Completed", "Cancelled"];

    private readonly PetCareDbContext _db;

    public DashboardController(PetCareDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var sevenDaysAgo = today.AddDays(-6);

        var totalRevenue = await _db.Appointments
            .Where(a => a.Status == "Completed")
            .SumAsync(a => (decimal?)a.TotalPrice, cancellationToken) ?? 0m;

        var todayAppointments = await _db.Appointments
            .CountAsync(a => a.AppointmentDate == today && a.Status != "Cancelled", cancellationToken);

        var pendingAppointments = await _db.Appointments
            .CountAsync(a => a.Status == "Pending", cancellationToken);

        var totalPets = await _db.Pets
            .CountAsync(p => p.IsActive, cancellationToken);

        var totalCustomers = await _db.Users
            .CountAsync(u => u.Role == "Customer" && u.IsActive, cancellationToken);

        var averageRatingNullable = await _db.Reviews
            .AverageAsync(r => (double?)r.Rating, cancellationToken);
        var averageRating = averageRatingNullable.HasValue
            ? Math.Round(averageRatingNullable.Value, 1)
            : 0.0;

        // Module Hóa đơn & Khách sạn: tiền đã thu thực tế và số phòng đang có khách
        var collectedRevenue = await _db.Invoices
            .Where(i => i.Status == "Paid")
            .SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m;

        var occupiedRooms = await _db.Boardings
            .Where(b => b.Status == "CheckedIn")
            .Select(b => b.RoomId)
            .Distinct()
            .CountAsync(cancellationToken);

        var statusCountsRaw = await _db.Appointments
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var statusBreakdown = OrderedStatuses
            .Select(s => new StatusCountDto
            {
                Status = s,
                Count = statusCountsRaw.GetValueOrDefault(s, 0)
            })
            .ToList();

        var topServices = await _db.AppointmentItems
            .AsNoTracking()
            .Where(i => i.Appointment!.Status == "Completed")
            .GroupBy(i => new { i.ServiceId, ServiceName = i.Service!.Name })
            .Select(g => new TopServiceDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                BookingCount = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.UnitPrice * x.Quantity)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenByDescending(x => x.BookingCount)
            .Take(5)
            .ToListAsync(cancellationToken);

        var weekAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.AppointmentDate >= sevenDaysAgo && a.AppointmentDate <= today)
            .Select(a => new { a.AppointmentDate, a.Status, a.TotalPrice })
            .ToListAsync(cancellationToken);

        var revenueByDay = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = sevenDaysAgo.AddDays(offset);
                var dayAppts = weekAppointments.Where(a => a.AppointmentDate == date).ToList();
                return new DailyRevenueDto
                {
                    Date = date,
                    Label = date.ToString("dd/MM"),
                    Revenue = dayAppts.Where(a => a.Status == "Completed").Sum(a => a.TotalPrice),
                    AppointmentCount = dayAppts.Count(a => a.Status != "Cancelled")
                };
            })
            .ToList();

        var upcomingReminders = await _db.HealthRecords
            .AsNoTracking()
            .Include(h => h.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(h => h.Staff)
            .Where(h => h.NextDueDate != null && h.NextDueDate >= today)
            .OrderBy(h => h.NextDueDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        var recentAppointments = await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Customer)
            .Include(a => a.Pet)
            .Include(a => a.Staff)
            .Include(a => a.Review)
            .Include(a => a.Items)
                .ThenInclude(i => i.Service)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.CreatedAt)
            .Take(8)
            .ToListAsync(cancellationToken);

        return Ok(new DashboardSummaryDto
        {
            TotalRevenue = totalRevenue,
            TodayAppointments = todayAppointments,
            PendingAppointments = pendingAppointments,
            TotalPets = totalPets,
            TotalCustomers = totalCustomers,
            AverageRating = averageRating,
            CollectedRevenue = collectedRevenue,
            OccupiedRooms = occupiedRooms,
            StatusBreakdown = statusBreakdown,
            TopServices = topServices,
            RevenueByDay = revenueByDay,
            UpcomingReminders = upcomingReminders.Select(DtoMapper.ToHealthRecordDto).ToList(),
            RecentAppointments = recentAppointments.Select(DtoMapper.ToAppointmentDto).ToList()
        });
    }
}
