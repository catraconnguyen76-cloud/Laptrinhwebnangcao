namespace PetCareHub.Api.DTOs;

public class DashboardSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public int TodayAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public int TotalPets { get; set; }
    public int TotalCustomers { get; set; }
    public double AverageRating { get; set; }
    public decimal CollectedRevenue { get; set; } // Tổng tiền các hóa đơn đã thu (Paid)
    public int OccupiedRooms { get; set; } // Số phòng đang có khách (lượt lưu trú CheckedIn)
    public IReadOnlyList<StatusCountDto> StatusBreakdown { get; set; } = Array.Empty<StatusCountDto>();
    public IReadOnlyList<TopServiceDto> TopServices { get; set; } = Array.Empty<TopServiceDto>();
    public IReadOnlyList<DailyRevenueDto> RevenueByDay { get; set; } = Array.Empty<DailyRevenueDto>();
    public IReadOnlyList<HealthRecordDto> UpcomingReminders { get; set; } = Array.Empty<HealthRecordDto>();
    public IReadOnlyList<AppointmentDto> RecentAppointments { get; set; } = Array.Empty<AppointmentDto>();
}

public class StatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TopServiceDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class DailyRevenueDto
{
    public DateOnly Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int AppointmentCount { get; set; }
}
