using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class BookingsController : Controller
{
    private const string HotelCategorySlug = "khach-san-thu-cung";

    private readonly PetCareApiClient _api;

    public BookingsController(PetCareApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? status, string? search, int page = 1)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để theo dõi lịch hẹn.";
            return RedirectToAction("Login", "Account", new { returnUrl = "/Bookings" });
        }

        var apptTask = _api.GetAppointmentsAsync(status: status, search: search, page: page, pageSize: 10);
        var staffTask = _api.GetStaffAsync();
        await Task.WhenAll(apptTask, staffTask);

        if (!apptTask.Result.Success)
        {
            TempData["Error"] = apptTask.Result.ErrorMessage ?? "Không thể tải danh sách lịch hẹn.";
        }

        var vm = new BookingsIndexViewModel
        {
            Appointments = apptTask.Result.Data ?? new PagedResult<AppointmentDto>(),
            StaffMembers = staffTask.Result.Data ?? new List<StaffSummaryDto>(),
            StatusFilter = status,
            Search = search,
            Page = page
        };

        return View(vm);
    }

    public async Task<IActionResult> Create(int? serviceId, int? petId)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để đặt lịch chăm sóc thú cưng.";
            var returnUrl = serviceId.HasValue ? $"/Bookings/Create?serviceId={serviceId}" : "/Bookings/Create";
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var petsTask = _api.GetPetsAsync();
        var servicesTask = _api.GetServicesAsync(page: 1, pageSize: 50);
        var catsTask = _api.GetCategoriesAsync();
        var staffTask = _api.GetStaffAsync();

        await Task.WhenAll(petsTask, servicesTask, catsTask, staffTask);

        // Khách sạn thú cưng tính theo đêm nên đặt ở trang /Hotel, ẩn khỏi form đặt lịch theo khung giờ
        var hotelCategoryIds = (catsTask.Result.Data ?? new List<CategoryDto>())
            .Where(c => c.Slug == HotelCategorySlug)
            .Select(c => c.Id)
            .ToHashSet();

        var vm = new CreateBookingViewModel
        {
            Pets = petsTask.Result.Data ?? new List<PetDto>(),
            Services = (servicesTask.Result.Data?.Items ?? new List<ServiceDto>())
                .Where(s => !hotelCategoryIds.Contains(s.CategoryId))
                .ToList(),
            Categories = (catsTask.Result.Data ?? new List<CategoryDto>())
                .Where(c => !hotelCategoryIds.Contains(c.Id))
                .ToList(),
            StaffMembers = staffTask.Result.Data ?? new List<StaffSummaryDto>(),
            PreselectedServiceId = serviceId,
            PreselectedPetId = petId,
            ApiBaseUrl = _api.ApiBaseUrl
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusRequest
        {
            Status = "Cancelled"
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể hủy lịch hẹn.";
        }
        else
        {
            TempData["Success"] = $"Đã hủy lịch hẹn {res.Data?.BookingCode}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reschedule(int id, DateOnly appointmentDate, string timeSlot, int? staffId, string? customerNotes)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.UpdateAppointmentAsync(id, new UpdateAppointmentRequest
        {
            AppointmentDate = appointmentDate,
            TimeSlot = timeSlot,
            StaffId = staffId,
            CustomerNotes = customerNotes
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể đổi lịch hẹn.";
        }
        else
        {
            TempData["Success"] = $"Đã cập nhật lịch hẹn {res.Data?.BookingCode} sang {appointmentDate:dd/MM/yyyy} lúc {timeSlot}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Review(int appointmentId, int? serviceId, int rating, string? comment)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.CreateReviewAsync(new CreateReviewRequest
        {
            AppointmentId = appointmentId,
            ServiceId = serviceId,
            Rating = rating,
            Comment = comment
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể gửi đánh giá.";
        }
        else
        {
            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá dịch vụ!";
        }
        return RedirectToAction(nameof(Index));
    }
}
