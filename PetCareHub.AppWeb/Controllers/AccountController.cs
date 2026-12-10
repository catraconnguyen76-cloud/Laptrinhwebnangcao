using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class AccountController : Controller
{
    private readonly PetCareApiClient _api;

    public AccountController(PetCareApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (_api.GetCurrentUser() is not null)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var res = await _api.LoginAsync(new LoginRequest
        {
            Email = model.Email.Trim(),
            Password = model.Password
        });

        if (!res.Success || res.Data is null)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Email hoặc mật khẩu chưa đúng.");
            return View(model);
        }

        _api.SetSessionAuth(res.Data);
        TempData["Success"] = $"Chào mừng {res.Data.User.FullName} quay trở lại PetCare Hub!";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        if (res.Data.User.Role is "Admin" or "Staff")
        {
            return RedirectToAction("Dashboard", "Admin");
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> DemoLogin(string email, string? returnUrl = null)
    {
        var res = await _api.LoginAsync(new LoginRequest
        {
            Email = email,
            Password = "Password123!"
        });

        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Đăng nhập nhanh thất bại.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        _api.SetSessionAuth(res.Data);
        TempData["Success"] = $"Đã đăng nhập tài khoản {res.Data.User.FullName} ({res.Data.User.Role}).";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (res.Data.User.Role is "Admin" or "Staff")
        {
            return RedirectToAction("Dashboard", "Admin");
        }

        return RedirectToAction("Index", "Pets");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (_api.GetCurrentUser() is not null)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var res = await _api.RegisterAsync(new RegisterRequest
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            Password = model.Password
        });

        if (!res.Success || res.Data is null)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Không thể đăng ký tài khoản.");
            return View(model);
        }

        _api.SetSessionAuth(res.Data);
        TempData["Success"] = "Đăng ký tài khoản thành công! Hãy thêm hồ sơ thú cưng của bạn.";
        return RedirectToAction("Index", "Pets");
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = _api.GetCurrentUser();
        if (user is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl = "/Account/Profile" });
        }

        var meRes = await _api.GetMeAsync();
        if (meRes.Success && meRes.Data is not null)
        {
            _api.UpdateSessionUser(meRes.Data);
            user = meRes.Data;
        }

        return View(new ProfileViewModel { Profile = user });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest model)
    {
        if (_api.GetCurrentUser() is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var res = await _api.UpdateProfileAsync(model);
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật hồ sơ.";
        }
        else
        {
            _api.UpdateSessionUser(res.Data);
            TempData["Success"] = "Đã cập nhật thông tin cá nhân.";
        }

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    public IActionResult Logout()
    {
        _api.ClearSessionAuth();
        TempData["Success"] = "Bạn đã đăng xuất.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Token()
    {
        var token = _api.GetToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return Unauthorized(new { message = "Chưa đăng nhập." });
        }
        return Json(new { token, apiBaseUrl = _api.ApiBaseUrl });
    }
}
