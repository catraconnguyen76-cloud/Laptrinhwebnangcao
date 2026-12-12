using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

// Trang quản trị Khách sạn thú cưng, dùng chung khu /Admin với AdminController
[Route("Admin")]
public class AdminHotelController : Controller
{
    private readonly PetCareApiClient _api;

    public AdminHotelController(PetCareApiClient api)
    {
        _api = api;
    }

    private IActionResult? EnsureStaffOrAdmin(bool adminOnly = false)
    {
        var user = _api.GetCurrentUser();
        if (user is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để truy cập trang quản trị.";
            return RedirectToAction("Login", "Account", new { returnUrl = Request.Path });
        }

        if (user.Role is not ("Admin" or "Staff"))
        {
            TempData["Error"] = "Bạn không có quyền truy cập khu vực quản trị.";
            return RedirectToAction("Index", "Home");
        }

        if (adminOnly && user.Role != "Admin")
        {
            TempData["Error"] = "Chức năng này chỉ dành cho Quản trị viên (Admin).";
            return Redirect("/Admin/Rooms");
        }

        return null;
    }

    [HttpGet("Boardings")]
    public async Task<IActionResult> Boardings(string? status, string? search, int page = 1)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.GetBoardingsAsync(status, search, page, 15);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách lưu trú.";
        }

        return View(new AdminBoardingsViewModel
        {
            Boardings = res.Data ?? new PagedResult<BoardingDto>(),
            StatusFilter = status,
            Search = search,
            Page = page
        });
    }

    [HttpPost("UpdateBoardingStatus")]
    public async Task<IActionResult> UpdateBoardingStatus(int id, string status, string? staffNotes)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.UpdateBoardingStatusAsync(id, new UpdateBoardingStatusRequest
        {
            Status = status,
            StaffNotes = staffNotes
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật trạng thái lưu trú.";
        }
        else
        {
            TempData["Success"] = $"Đã chuyển {res.Data?.BoardingCode} sang trạng thái {HotelUi.BoardingStatusLabel(status)}.";
        }
        return Redirect("/Admin/Boardings");
    }

    [HttpGet("Rooms")]
    public async Task<IActionResult> Rooms()
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.GetPetRoomsAsync(includeInactive: true);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách phòng.";
        }

        return View(new AdminRoomsViewModel { Rooms = res.Data ?? new List<PetRoomDto>() });
    }

    [HttpPost("SaveRoom")]
    public async Task<IActionResult> SaveRoom(int? id, CreatePetRoomRequest model)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = id.HasValue && id.Value > 0
            ? await _api.UpdatePetRoomAsync(id.Value, model)
            : await _api.CreatePetRoomAsync(model);

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể lưu phòng.";
        }
        else
        {
            TempData["Success"] = $"Đã lưu phòng {res.Data?.Code}.";
        }
        return Redirect("/Admin/Rooms");
    }

    [HttpPost("DeleteRoom")]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = await _api.DeletePetRoomAsync(id);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể xóa phòng.";
        }
        else
        {
            TempData["Success"] = "Đã xóa phòng.";
        }
        return Redirect("/Admin/Rooms");
    }
}
