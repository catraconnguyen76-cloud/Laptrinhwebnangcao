using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class ServicesController : Controller
{
    private readonly PetCareApiClient _api;

    public ServicesController(PetCareApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(int? categoryId, string? petType, string? search, string? sort, int page = 1)
    {
        var categoriesTask = _api.GetCategoriesAsync();
        var servicesTask = _api.GetServicesAsync(categoryId, petType, search, featured: null, includeInactive: false, sort: sort, page: page, pageSize: 9);

        await Task.WhenAll(categoriesTask, servicesTask);

        var vm = new ServicesIndexViewModel
        {
            Categories = categoriesTask.Result.Data ?? new List<CategoryDto>(),
            Services = servicesTask.Result.Data ?? new PagedResult<ServiceDto>(),
            CategoryId = categoryId,
            PetType = petType,
            Search = search,
            Sort = sort,
            Page = page
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var res = await _api.GetServiceByIdAsync(id);
        if (!res.Success || res.Data is null)
        {
            TempData["Error"] = res.ErrorMessage ?? "Không tìm thấy dịch vụ.";
            return RedirectToAction(nameof(Index));
        }

        var relatedRes = await _api.GetServicesAsync(categoryId: res.Data.CategoryId, page: 1, pageSize: 4);
        var related = (relatedRes.Data?.Items ?? new List<ServiceDto>())
            .Where(s => s.Id != id)
            .Take(3)
            .ToList();

        var vm = new ServiceDetailsViewModel
        {
            Service = res.Data,
            RelatedServices = related
        };

        return View(vm);
    }
}
