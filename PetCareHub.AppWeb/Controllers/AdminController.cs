using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class AdminController : Controller
{
    private readonly PetCareApiClient _api;

    public AdminController(PetCareApiClient api)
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

        if (adminOnly && user.Role != "Admin")
        {
            TempData["Error"] = "Chức năng này chỉ dành cho Quản trị viên (Admin).";
            return RedirectToAction(nameof(Dashboard));
        }

        if (user.Role is not ("Admin" or "Staff"))
        {
            TempData["Error"] = "Bạn không có quyền truy cập khu vực quản trị.";
            return RedirectToAction("Index", "Home");
        }

        return null;
    }

    public async Task<IActionResult> Dashboard()
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.GetDashboardSummaryAsync();
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải dữ liệu bảng điều khiển.";
            return View(new AdminDashboardViewModel());
        }

        return View(new AdminDashboardViewModel { Summary = res.Data });
    }

    public async Task<IActionResult> Appointments(string? status, string? date, string? search, int page = 1)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var apptTask = _api.GetAppointmentsAsync(status, date, search, page, 15);
        var staffTask = _api.GetStaffAsync();
        await Task.WhenAll(apptTask, staffTask);

        if (!apptTask.Result.Success)
        {
            TempData["Error"] = apptTask.Result.ErrorMessage ?? "Không thể tải danh sách lịch hẹn.";
        }

        return View(new AdminAppointmentsViewModel
        {
            Appointments = apptTask.Result.Data ?? new PagedResult<AppointmentDto>(),
            StaffMembers = staffTask.Result.Data ?? new List<StaffSummaryDto>(),
            StatusFilter = status,
            DateFilter = date,
            Search = search,
            Page = page
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateAppointmentStatus(int id, string status, int? staffId, string? staffNotes)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.UpdateAppointmentStatusAsync(id, new UpdateAppointmentStatusRequest
        {
            Status = status,
            StaffId = staffId,
            StaffNotes = staffNotes
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật trạng thái lịch hẹn.";
        }
        else
        {
            TempData["Success"] = $"Đã cập nhật lịch hẹn {res.Data?.BookingCode} sang trạng thái {UiHelpers.StatusLabel(status)}.";
        }
        return RedirectToAction(nameof(Appointments));
    }

    [HttpPost]
    public async Task<IActionResult> QuickAddHealthRecord(CreateHealthRecordRequest model)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.CreateHealthRecordAsync(model);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể lưu hồ sơ sức khỏe.";
        }
        else
        {
            TempData["Success"] = "Đã thêm hồ sơ sức khỏe cho thú cưng.";
        }
        return RedirectToAction(nameof(Appointments));
    }

    public async Task<IActionResult> Services()
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var catTask = _api.GetCategoriesAsync(includeInactive: true);
        var svcTask = _api.GetServicesAsync(includeInactive: true, page: 1, pageSize: 50);
        await Task.WhenAll(catTask, svcTask);

        return View(new AdminServicesViewModel
        {
            Categories = catTask.Result.Data ?? new List<CategoryDto>(),
            Services = svcTask.Result.Data ?? new PagedResult<ServiceDto>()
        });
    }

    [HttpPost]
    public async Task<IActionResult> SaveCategory(int? id, CreateCategoryRequest model)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = id.HasValue && id.Value > 0
            ? await _api.UpdateCategoryAsync(id.Value, model)
            : await _api.CreateCategoryAsync(model);

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể lưu danh mục.";
        }
        else
        {
            TempData["Success"] = $"Đã lưu danh mục {res.Data?.Name}.";
        }
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = await _api.DeleteCategoryAsync(id);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể xóa danh mục.";
        }
        else
        {
            TempData["Success"] = "Đã xóa danh mục.";
        }
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public async Task<IActionResult> SaveService(int? id, CreateServiceRequest model)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = id.HasValue && id.Value > 0
            ? await _api.UpdateServiceAsync(id.Value, model)
            : await _api.CreateServiceAsync(model);

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể lưu dịch vụ.";
        }
        else
        {
            TempData["Success"] = $"Đã lưu dịch vụ {res.Data?.Name}.";
        }
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteService(int id)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = await _api.DeleteServiceAsync(id);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể xóa dịch vụ.";
        }
        else
        {
            TempData["Success"] = "Đã xóa dịch vụ.";
        }
        return RedirectToAction(nameof(Services));
    }

    public async Task<IActionResult> HealthRecords(int? petId, string? recordType, bool upcomingOnly = false)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var recTask = _api.GetHealthRecordsAsync(petId, recordType, upcomingOnly);
        var petsTask = _api.GetPetsAsync();
        await Task.WhenAll(recTask, petsTask);

        return View(new AdminHealthRecordsViewModel
        {
            Records = recTask.Result.Data ?? new List<HealthRecordDto>(),
            Pets = petsTask.Result.Data ?? new List<PetDto>(),
            PetId = petId,
            RecordType = recordType,
            UpcomingOnly = upcomingOnly
        });
    }

    [HttpPost]
    public async Task<IActionResult> SaveHealthRecord(int? id, CreateHealthRecordRequest model)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        if (id.HasValue && id.Value > 0)
        {
            var updRes = await _api.UpdateHealthRecordAsync(id.Value, new UpdateHealthRecordRequest
            {
                RecordType = model.RecordType,
                Title = model.Title,
                Diagnosis = model.Diagnosis,
                Treatment = model.Treatment,
                WeightKg = model.WeightKg,
                NextDueDate = model.NextDueDate
            });
            if (!updRes.Success) TempData["Error"] = updRes.ErrorMessage ?? "Không thể cập nhật hồ sơ.";
            else TempData["Success"] = "Đã cập nhật hồ sơ sức khỏe.";
        }
        else
        {
            var crtRes = await _api.CreateHealthRecordAsync(model);
            if (!crtRes.Success) TempData["Error"] = crtRes.ErrorMessage ?? "Không thể tạo hồ sơ.";
            else TempData["Success"] = "Đã thêm hồ sơ sức khỏe mới.";
        }

        return RedirectToAction(nameof(HealthRecords));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteHealthRecord(int id)
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.DeleteHealthRecordAsync(id);
        if (!res.Success) TempData["Error"] = res.ErrorMessage ?? "Không thể xóa hồ sơ.";
        else TempData["Success"] = "Đã xóa hồ sơ sức khỏe.";

        return RedirectToAction(nameof(HealthRecords));
    }

    public async Task<IActionResult> Users(string? role, string? search)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = await _api.GetUsersAsync(role, search);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách người dùng.";
        }

        return View(new AdminUsersViewModel
        {
            Users = res.Data ?? new List<UserListDto>(),
            RoleFilter = role,
            Search = search
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateUserRole(int id, string role, bool isActive, string? specialization)
    {
        if (EnsureStaffOrAdmin(adminOnly: true) is { } redirect) return redirect;

        var res = await _api.UpdateUserRoleAsync(id, new UpdateUserRoleRequest
        {
            Role = role,
            IsActive = isActive,
            Specialization = specialization
        });

        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật quyền tài khoản.";
        }
        else
        {
            TempData["Success"] = $"Đã cập nhật tài khoản {res.Data?.FullName}.";
        }
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> AiInsights()
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var statusTask = _api.GetMlStatusAsync();
        var petsTask = _api.GetPetsAsync();
        await Task.WhenAll(statusTask, petsTask);

        var vm = new AdminAiInsightsViewModel
        {
            Status = statusTask.Result.Success ? statusTask.Result.Data : null,
            Pets = petsTask.Result.Data ?? new List<PetDto>(),
            ErrorMessage = statusTask.Result.Success ? null : (statusTask.Result.ErrorMessage ?? "Không thể tải trạng thái mô hình ML.NET.")
        };

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> RetrainMl()
    {
        if (EnsureStaffOrAdmin() is { } redirect) return redirect;

        var res = await _api.RetrainMlModelsAsync();
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể huấn luyện lại mô hình ML.NET.";
        }
        else
        {
            TempData["Success"] = $"Đã huấn luyện lại {res.Data.Models.Count} mô hình ML.NET thành công!";
        }
        return RedirectToAction(nameof(AiInsights));
    }
}
