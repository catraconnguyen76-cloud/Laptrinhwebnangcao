using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class HotelController : Controller
{
    private readonly PetCareApiClient _api;

    public HotelController(PetCareApiClient api)
    {
        _api = api;
    }

    // GET /Hotel?checkIn=2026-12-20&checkOut=2026-12-22&petId=1
    public async Task<IActionResult> Index(DateOnly? checkIn, DateOnly? checkOut, int? petId)
    {
        var isLoggedIn = _api.GetCurrentUser() is not null;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var isSearch = checkIn.HasValue && checkOut.HasValue;

        var vm = new HotelIndexViewModel
        {
            CheckIn = checkIn ?? today,
            CheckOut = checkOut ?? today.AddDays(1),
            PetId = petId,
            IsSearch = isSearch,
            IsLoggedIn = isLoggedIn
        };

        if (isLoggedIn)
        {
            var petsRes = await _api.GetPetsAsync();
            vm.Pets = petsRes.Data ?? new List<PetDto>();
        }

        var roomsRes = isSearch
            ? await _api.GetAvailableRoomsAsync(vm.CheckIn, vm.CheckOut, petId)
            : await _api.GetPetRoomsAsync();

        if (!roomsRes.Success)
        {
            TempData["Error"] = roomsRes.ErrorMessage ?? "Không thể tải danh sách phòng.";
        }

        vm.Rooms = roomsRes.Data ?? new List<PetRoomDto>();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Book(CreateBoardingRequest model)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để đặt phòng.";
            return RedirectToAction("Login", "Account", new { returnUrl = "/Hotel" });
        }

        var res = await _api.CreateBoardingAsync(model);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể đặt phòng.";
            return RedirectToAction(nameof(Index), new
            {
                checkIn = model.CheckInDate.ToString("yyyy-MM-dd"),
                checkOut = model.CheckOutDate.ToString("yyyy-MM-dd"),
                petId = model.PetId
            });
        }

        TempData["Success"] = $"Đặt phòng thành công! Mã lưu trú: {res.Data?.BoardingCode} - Tổng tiền dự kiến {UiHelpers.FormatVnd(res.Data?.TotalPrice ?? 0)}.";
        return RedirectToAction(nameof(MyStays));
    }

    public async Task<IActionResult> MyStays(string? status, int page = 1)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để xem lượt lưu trú.";
            return RedirectToAction("Login", "Account", new { returnUrl = "/Hotel/MyStays" });
        }

        var res = await _api.GetBoardingsAsync(status, null, page, 10);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách lưu trú.";
        }

        return View(new MyBoardingsViewModel
        {
            Boardings = res.Data ?? new PagedResult<BoardingDto>(),
            StatusFilter = status,
            Page = page
        });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.UpdateBoardingStatusAsync(id, new UpdateBoardingStatusRequest { Status = "Cancelled" });
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể hủy lượt lưu trú.";
        }
        else
        {
            TempData["Success"] = $"Đã hủy lượt lưu trú {res.Data?.BoardingCode}.";
        }
        return RedirectToAction(nameof(MyStays));
    }
}
