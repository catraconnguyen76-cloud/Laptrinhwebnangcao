using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class PetsController : Controller
{
    private readonly PetCareApiClient _api;

    public PetsController(PetCareApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? species, string? search)
    {
        if (_api.GetCurrentUser() is null)
        {
            TempData["Warning"] = "Vui lòng đăng nhập để xem hồ sơ thú cưng.";
            return RedirectToAction("Login", "Account", new { returnUrl = "/Pets" });
        }

        var res = await _api.GetPetsAsync(species, search);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể tải danh sách thú cưng.";
        }

        return View(new PetsIndexViewModel
        {
            Pets = res.Data ?? new List<PetDto>(),
            SpeciesFilter = species,
            Search = search
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        if (_api.GetCurrentUser() is null)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = $"/Pets/Details/{id}" });
        }

        var res = await _api.GetPetByIdAsync(id);
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không tìm thấy thông tin thú cưng.";
            return RedirectToAction(nameof(Index));
        }

        var pet = res.Data;
        float? ageMonths = pet.BirthDate.HasValue
            ? (float)Math.Max(1.0, (DateTime.Today - pet.BirthDate.Value.ToDateTime(TimeOnly.MinValue)).TotalDays / 30.4375)
            : null;

        var aiRes = await _api.RecommendServicesAsync(new MlRecommendRequest
        {
            PetId = pet.Id,
            Species = pet.Species,
            WeightKg = pet.WeightKg.HasValue ? (float)pet.WeightKg.Value : null,
            AgeMonths = ageMonths,
            Notes = pet.MedicalNotes
        });

        return View(new PetDetailsViewModel
        {
            Pet = pet,
            AiRecommendations = aiRes.Success ? aiRes.Data : null
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePetRequest model)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.CreatePetAsync(model);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể thêm thú cưng.";
        }
        else
        {
            TempData["Success"] = $"Đã thêm hồ sơ cho bé {res.Data?.Name}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UpdatePetRequest model)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        model.IsActive = true;
        var res = await _api.UpdatePetAsync(id, model);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật thú cưng.";
        }
        else
        {
            TempData["Success"] = $"Đã cập nhật hồ sơ bé {res.Data?.Name}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (_api.GetCurrentUser() is null) return RedirectToAction("Login", "Account");

        var res = await _api.DeletePetAsync(id);
        if (!res.Success)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không thể xóa thú cưng.";
        }
        else
        {
            TempData["Success"] = "Đã xóa hồ sơ thú cưng.";
        }
        return RedirectToAction(nameof(Index));
    }
}
