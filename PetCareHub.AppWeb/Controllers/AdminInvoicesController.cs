using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

// Trang quản trị Hóa đơn, dùng chung khu /Admin với AdminController
[Route("Admin")]
public class AdminInvoicesController : Controller
{
    private readonly PetCareApiClient _api;

    public AdminInvoicesController(PetCareApiClient api)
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
            return Redirect("/Admin/Invoices");
        }

        return null;
    }

    [HttpGet("Invoices")]
    public async Task<IActionResult> Invoices(string? status, string? search, int page = 1)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.GetInvoicesAsync(status, search, page, 15);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách hóa đơn.";
        }

        return View(new AdminInvoicesViewModel
        {
            Invoices = res.Data ?? new PagedResult<InvoiceDto>(),
            StatusFilter = status,
            Search = search,
            Page = page,
            IsAdmin = _api.GetCurrentUser()?.Role == "Admin"
        });
    }

    [HttpPost("PayInvoice")]
    public async Task<IActionResult> PayInvoice(int id, string paymentMethod, string? notes, string? returnUrl)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.PayInvoiceAsync(id, new PayInvoiceRequest
        {
            PaymentMethod = paymentMethod,
            Notes = notes
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể xác nhận thu tiền.";
        }
        else
        {
            TempData["Success"] = $"Đã thu {UiHelpers.FormatVnd(res.Data?.TotalAmount ?? 0)} cho hóa đơn {res.Data?.InvoiceCode} ({InvoiceUi.PaymentMethodLabel(paymentMethod)}).";
        }
        return Redirect(SafeReturnUrl(returnUrl));
    }

    [HttpPost("CancelInvoice")]
    public async Task<IActionResult> CancelInvoice(int id, string? reason, string? returnUrl)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Vui lòng nhập lý do hủy hóa đơn.";
            return Redirect(SafeReturnUrl(returnUrl));
        }

        var res = await _api.CancelInvoiceAsync(id, new CancelInvoiceRequest { Reason = reason });
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể hủy hóa đơn.";
        }
        else
        {
            TempData["Success"] = $"Đã hủy hóa đơn {res.Data?.InvoiceCode}.";
        }
        return Redirect(SafeReturnUrl(returnUrl));
    }

    // Quay lại đúng trang đang lọc, chỉ chấp nhận đường dẫn nội bộ
    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/Admin/Invoices";
}
