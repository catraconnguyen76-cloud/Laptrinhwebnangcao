using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

// Trang hóa đơn của khách hàng: danh sách và bản in chi tiết
public class InvoicesController : Controller
{
    private readonly PetCareApiClient _api;

    public InvoicesController(PetCareApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? status, int page = 1)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để xem hóa đơn.";
            return RedirectToAction("Login", "Account", new { returnUrl = "/Invoices" });
        }

        var res = await _api.GetInvoicesAsync(status, null, page, 10);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách hóa đơn.";
        }

        return View(new MyInvoicesViewModel
        {
            Invoices = res.Data ?? new PagedResult<InvoiceDto>(),
            StatusFilter = status,
            Page = page
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = _api.GetCurrentUser();
        if (user is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để xem hóa đơn.";
            return RedirectToAction("Login", "Account", new { returnUrl = $"/Invoices/Details/{id}" });
        }

        var res = await _api.GetInvoiceAsync(id);
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không tìm thấy hóa đơn.";
            return RedirectToAction(nameof(Index));
        }

        return View(new InvoiceDetailsViewModel
        {
            Invoice = res.Data,
            IsStaffView = user.Role is "Admin" or "Staff"
        });
    }
}
