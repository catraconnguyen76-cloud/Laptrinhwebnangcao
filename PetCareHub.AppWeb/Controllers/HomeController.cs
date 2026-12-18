using Microsoft.AspNetCore.Mvc;
using PetCareHub.AppWeb.Models;
using PetCareHub.AppWeb.Services;

namespace PetCareHub.AppWeb.Controllers;

public class HomeController : Controller
{
    private readonly PetCareApiClient _api;

    public HomeController(PetCareApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index()
    {
        var healthTask = _api.GetHealthAsync();
        var catTask = _api.GetCategoriesAsync();
        var featuredTask = _api.GetServicesAsync(featured: true, page: 1, pageSize: 6);
        var staffTask = _api.GetStaffAsync();
        var reviewTask = _api.GetReviewsAsync();
        var roomsTask = _api.GetPetRoomsAsync();
        var allServicesTask = _api.GetServicesAsync(page: 1, pageSize: 100);

        await Task.WhenAll(healthTask, catTask, featuredTask, staffTask, reviewTask, roomsTask, allServicesTask);

        var categories = catTask.Result.Data ?? new List<CategoryDto>();
        var totalFromCategories = categories.Sum(c => c.ServiceCount);

        var vm = new HomeViewModel
        {
            ApiHealthy = healthTask.Result.Success,
            Categories = categories,
            FeaturedServices = featuredTask.Result.Data?.Items ?? new List<ServiceDto>(),
            TotalServicesCount = totalFromCategories > 0 ? totalFromCategories : (featuredTask.Result.Data?.TotalCount ?? 0),
            StaffMembers = staffTask.Result.Data ?? new List<StaffSummaryDto>(),
            Reviews = (reviewTask.Result.Data ?? new List<ReviewDto>()).Take(6).ToList(),
            Rooms = roomsTask.Result.Data ?? new List<PetRoomDto>(),
            AllServices = allServicesTask.Result.Data?.Items ?? new List<ServiceDto>(),
            ApiBaseUrl = _api.ApiBaseUrl
        };

        return View(vm);
    }

    public IActionResult Error() => View();
}
