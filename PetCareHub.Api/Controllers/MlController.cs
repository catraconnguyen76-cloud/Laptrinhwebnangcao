using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/ml")]
public class MlController : ApiControllerBase
{
    private static readonly string[] ActiveAppointmentStatuses = ["Pending", "Confirmed", "InProgress"];

    private static readonly Dictionary<string, string> IntentLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["greeting"] = "Chào hỏi & Hỗ trợ chung",
        ["price_inquiry"] = "Hỏi bảng giá dịch vụ",
        ["grooming_spa"] = "Tắm, Grooming & Spa",
        ["vet_health"] = "Khám & Điều trị Thú y",
        ["vaccination"] = "Tiêm phòng & Tẩy giun",
        ["pet_hotel"] = "Khách sạn & Daycare",
        ["booking_slots"] = "Lịch trống & Đặt hẹn",
        ["staff_info"] = "Đội ngũ Bác sĩ & Chuyên viên"
    };

    private readonly PetCareMlService _mlService;
    private readonly PetCareDbContext _db;

    public MlController(PetCareMlService mlService, PetCareDbContext db)
    {
        _mlService = mlService;
        _db = db;
    }

    [HttpPost("chat")]
    [AllowAnonymous]
    public async Task<ActionResult<MlChatResponse>> Chat(
        [FromBody] MlChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Vui lòng nhập nội dung câu hỏi.");
        }

        var message = request.Message.Trim();
        var (intent, confidence, _) = _mlService.PredictChatIntent(message, request.PetSpecies);
        var intentLabel = IntentLabels.GetValueOrDefault(intent, "Tư vấn dịch vụ");
        var speciesTarget = PetCareMlService.NormalizeSpecies(request.PetSpecies);

        var services = await _db.Services
            .AsNoTracking()
            .Include(s => s.Category)
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.IsFeatured)
            .ThenBy(s => s.Price)
            .ToListAsync(cancellationToken);

        var filteredServices = speciesTarget == "All"
            ? services
            : services.Where(s => s.PetTypeTarget == speciesTarget || s.PetTypeTarget == "All").ToList();

        var queryNorm = PetCareMlService.NormalizeVietnamese(message);

        List<Service> suggested;
        List<MlQuickActionDto> quickActions;
        string reply;

        switch (intent)
        {
            case "grooming_spa":
            {
                suggested = PickMatchingServices(
                    filteredServices.Where(s => s.Category?.Slug is "tam-grooming" or "spa-huan-luyen"),
                    queryNorm,
                    3);
                var priceList = string.Join(", ", suggested.Select(s => $"{s.Name} ({s.Price:N0}đ)"));
                reply = suggested.Count > 0
                    ? $"PetCare Hub có các gói Tắm, Grooming & Spa rất phù hợp: {priceList}. Bạn có thể đặt lịch chọn chuyên viên ngay!"
                    : "PetCare Hub cung cấp đầy đủ dịch vụ Tắm gội thảo dược, cắt tỉa tạo kiểu và Spa bùn khoáng thư giãn.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt lịch Grooming & Spa", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Xem tất cả dịch vụ", Url = "/Services" }
                ];
                break;
            }
            case "vet_health":
            {
                suggested = PickMatchingServices(
                    filteredServices.Where(s => s.Category?.Slug == "kham-dieu-tri-thu-y"),
                    queryNorm,
                    3);
                var names = string.Join(", ", suggested.Select(s => $"{s.Name} ({s.Price:N0}đ)"));
                reply = suggested.Count > 0
                    ? $"Nếu thú cưng đang có dấu hiệu bất thường về sức khỏe, bạn nên đưa bé đến khám sớm với bác sĩ thú y. Dịch vụ gợi ý: {names}."
                    : "Đội ngũ bác sĩ thú y của PetCare Hub sẵn sàng thăm khám tổng quát, siêu âm và điều trị cho thú cưng của bạn.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt lịch khám ngay", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Xem dịch vụ Thú y", Url = "/Services" }
                ];
                break;
            }
            case "vaccination":
            {
                suggested = PickMatchingServices(
                    filteredServices.Where(s => s.Category?.Slug == "tiem-phong-xet-nghiem"),
                    queryNorm,
                    3);
                var names = string.Join(", ", suggested.Select(s => $"{s.Name} ({s.Price:N0}đ)"));
                reply = suggested.Count > 0
                    ? $"PetCare Hub sử dụng vaccine chính hãng kèm sổ theo dõi sức khỏe điện tử. Gợi ý phù hợp: {names}."
                    : "Chúng tôi cung cấp dịch vụ tiêm vaccine định kỳ và tẩy giun, phòng ve rận an toàn theo cân nặng.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt lịch tiêm phòng", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Hồ sơ sức khỏe thú cưng", Url = "/Pets" }
                ];
                break;
            }
            case "pet_hotel":
            {
                suggested = PickMatchingServices(
                    filteredServices.Where(s => s.Category?.Slug == "khach-san-thu-cung"),
                    queryNorm,
                    3);
                var names = string.Join(", ", suggested.Select(s => $"{s.Name} ({s.Price:N0}đ)"));
                reply = suggested.Count > 0
                    ? $"Khách sạn Thú cưng có phòng điều hòa 24/7, khử khuẩn UV và chế độ chăm sóc riêng: {names}."
                    : "PetCare Hub nhận lưu trú qua đêm và trông giữ ban ngày (Daycare) an toàn, sạch sẽ.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt phòng lưu trú", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Xem dịch vụ Khách sạn", Url = "/Services" }
                ];
                break;
            }
            case "price_inquiry":
            {
                suggested = PickMatchingServices(filteredServices, queryNorm, 4);
                var minPrice = filteredServices.Count > 0 ? filteredServices.Min(s => s.Price) : 0m;
                var maxPrice = filteredServices.Count > 0 ? filteredServices.Max(s => s.Price) : 0m;
                var sample = string.Join(", ", suggested.Take(3).Select(s => $"{s.Name}: {s.Price:N0}đ"));
                reply = filteredServices.Count > 0
                    ? $"Giá dịch vụ tại PetCare Hub hiện dao động từ {minPrice:N0}đ đến {maxPrice:N0}đ. Một số dịch vụ nổi bật: {sample}."
                    : "Bạn có thể xem bảng giá chi tiết từng dịch vụ trong mục Dịch vụ.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Xem bảng giá chi tiết", Url = "/Services" },
                    new MlQuickActionDto { Label = "Đặt lịch ngay", Url = "/Bookings/Create" }
                ];
                break;
            }
            case "booking_slots":
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var tomorrow = today.AddDays(1);
                var activeStaffCount = await _db.Users.CountAsync(
                    u => u.Role == "Staff" && u.IsActive,
                    cancellationToken);

                var todayBooked = await _db.Appointments
                    .AsNoTracking()
                    .Where(a => a.AppointmentDate == today && ActiveAppointmentStatuses.Contains(a.Status))
                    .GroupBy(a => a.TimeSlot)
                    .Select(g => new { Slot = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Slot, x => x.Count, cancellationToken);

                var tomorrowBooked = await _db.Appointments
                    .AsNoTracking()
                    .Where(a => a.AppointmentDate == tomorrow && ActiveAppointmentStatuses.Contains(a.Status))
                    .GroupBy(a => a.TimeSlot)
                    .Select(g => new { Slot = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Slot, x => x.Count, cancellationToken);

                var todayFree = AppointmentsController.ValidTimeSlots
                    .Where(slot => activeStaffCount > 0 && todayBooked.GetValueOrDefault(slot, 0) < activeStaffCount)
                    .ToList();
                var tomorrowFree = AppointmentsController.ValidTimeSlots
                    .Where(slot => activeStaffCount > 0 && tomorrowBooked.GetValueOrDefault(slot, 0) < activeStaffCount)
                    .ToList();

                var todayText = todayFree.Count > 0 ? string.Join(", ", todayFree) : "Đã kín lịch";
                var tomorrowText = tomorrowFree.Count > 0 ? string.Join(", ", tomorrowFree) : "Đã kín lịch";

                reply = $"PetCare Hub mở cửa từ 08:30 - 17:30 mỗi ngày (7 khung giờ). Hôm nay ({today:dd/MM}) còn trống: {todayText}. Ngày mai ({tomorrow:dd/MM}) còn trống: {tomorrowText}.";
                suggested = filteredServices.Take(3).ToList();
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt lịch giữ chỗ ngay", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Lịch hẹn của tôi", Url = "/Bookings" }
                ];
                break;
            }
            case "staff_info":
            {
                var staff = await _db.Users
                    .AsNoTracking()
                    .Where(u => u.Role == "Staff" && u.IsActive)
                    .OrderBy(u => u.Id)
                    .Select(u => new { u.FullName, u.Specialization })
                    .ToListAsync(cancellationToken);

                var staffText = staff.Count > 0
                    ? string.Join("; ", staff.Select(s =>
                        string.IsNullOrWhiteSpace(s.Specialization) ? s.FullName : $"{s.FullName} ({s.Specialization})"))
                    : "Đội ngũ bác sĩ thú y và chuyên viên grooming giàu kinh nghiệm";

                reply = $"Đội ngũ chuyên gia đang hoạt động tại PetCare Hub gồm: {staffText}. Bạn có thể chọn bác sĩ/chuyên viên khi đặt lịch.";
                suggested = filteredServices.Take(3).ToList();
                quickActions =
                [
                    new MlQuickActionDto { Label = "Đặt lịch chọn chuyên viên", Url = "/Bookings/Create" },
                    new MlQuickActionDto { Label = "Xem trang chủ", Url = "/" }
                ];
                break;
            }
            default:
            {
                suggested = filteredServices.Take(3).ToList();
                reply = "Xin chào! Mình là trợ lý AI (ML.NET) của PetCare Hub. Mình có thể giúp bạn tư vấn dịch vụ thú y, grooming & spa, tiêm phòng, khách sạn thú cưng, bảng giá hoặc kiểm tra khung giờ trống.";
                quickActions =
                [
                    new MlQuickActionDto { Label = "Khám phá dịch vụ", Url = "/Services" },
                    new MlQuickActionDto { Label = "Đặt lịch ngay", Url = "/Bookings/Create" }
                ];
                break;
            }
        }

        return Ok(new MlChatResponse
        {
            Reply = reply,
            DetectedIntent = intent,
            IntentLabel = intentLabel,
            Confidence = confidence,
            SuggestedServices = suggested.Select(ToSuggestedDto).ToList(),
            QuickActions = quickActions
        });
    }

    [HttpPost("recommend-services")]
    [AllowAnonymous]
    public async Task<ActionResult<MlRecommendResponse>> RecommendServices(
        [FromBody] MlRecommendRequest request,
        CancellationToken cancellationToken)
    {
        var species = request.Species;
        var weightKg = request.WeightKg;
        var ageMonths = request.AgeMonths;
        var notes = request.Notes;
        string? petName = null;

        if (request.PetId.HasValue)
        {
            var pet = await _db.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PetId.Value, cancellationToken);

            if (pet is null)
            {
                return ErrorMessage(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
            }

            petName = pet.Name;
            species ??= pet.Species;
            weightKg ??= pet.WeightKg.HasValue ? (float)pet.WeightKg.Value : null;

            if (!ageMonths.HasValue && pet.BirthDate.HasValue)
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                ageMonths = Math.Max(1f, (today.DayNumber - pet.BirthDate.Value.DayNumber) / 30f);
            }

            notes = string.Join(" ", new[] { pet.MedicalNotes, request.Notes }.Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        var normalizedSpecies = PetCareMlService.NormalizeSpecies(species);
        var effectiveWeight = weightKg ?? (normalizedSpecies == "Cat" ? 4.5f : 10f);
        var effectiveAge = ageMonths ?? 18f;

        var (predictedSlug, confidence, categoryScores) =
            _mlService.PredictServiceCategory(normalizedSpecies, effectiveWeight, effectiveAge, notes);

        var categories = await _db.ServiceCategories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Slug, cancellationToken);

        var predictedCategoryName = categories.TryGetValue(predictedSlug, out var matchedCat)
            ? matchedCat.Name
            : predictedSlug;

        var activeServices = await _db.Services
            .AsNoTracking()
            .Include(s => s.Category)
            .Include(s => s.Reviews)
            .Where(s => s.IsActive)
            .ToListAsync(cancellationToken);

        var speciesFiltered = normalizedSpecies == "All"
            ? activeServices
            : activeServices.Where(s => s.PetTypeTarget == normalizedSpecies || s.PetTypeTarget == "All").ToList();

        if (speciesFiltered.Count == 0)
        {
            speciesFiltered = activeServices;
        }

        var noteTokens = ExtractMeaningfulTokens(PetCareMlService.NormalizeVietnamese(notes));

        var scored = speciesFiltered
            .Select(s =>
            {
                var slug = s.Category?.Slug ?? string.Empty;
                var catProb = categoryScores.GetValueOrDefault(slug, 0.05);
                var serviceText = PetCareMlService.NormalizeVietnamese($"{s.Name} {s.Description}");
                var tokenMatches = noteTokens.Count(t => serviceText.Contains(t, StringComparison.Ordinal));
                var keywordBoost = Math.Min(0.20, tokenMatches * 0.06);
                var categoryBonus = slug == predictedSlug ? 0.15 : 0.0;
                var speciesBonus = normalizedSpecies != "All" && s.PetTypeTarget == normalizedSpecies ? 0.05 : 0.0;
                var rawScore = Math.Clamp(catProb * 0.75 + categoryBonus + keywordBoost + speciesBonus, 0.08, 0.99);

                var reason = slug == predictedSlug
                    ? $"Phù hợp trực tiếp nhóm \"{predictedCategoryName}\" cho {(petName ?? (normalizedSpecies == "Cat" ? "mèo" : normalizedSpecies == "Dog" ? "chó" : "thú cưng"))}"
                    : tokenMatches > 0
                        ? "Khớp với triệu chứng / nhu cầu mô tả của thú cưng"
                        : $"Dịch vụ bổ trợ được khuyên dùng cùng nhóm {predictedCategoryName}";

                return new
                {
                    Service = s,
                    Score = Math.Round(rawScore, 4),
                    Reason = reason,
                    IsPredictedCat = slug == predictedSlug
                };
            })
            .OrderByDescending(x => x.IsPredictedCat)
            .ThenByDescending(x => x.Score)
            .ThenByDescending(x => x.Service.IsFeatured)
            .Take(3)
            .Select(x => new MlServiceRecommendationDto
            {
                ServiceId = x.Service.Id,
                Name = x.Service.Name,
                CategoryName = x.Service.Category?.Name ?? string.Empty,
                Price = x.Service.Price,
                DurationMinutes = x.Service.DurationMinutes,
                ImageUrl = x.Service.ImageUrl ?? "/images/service-grooming.jpg",
                Score = x.Score,
                Reason = x.Reason
            })
            .ToList();

        var subject = string.IsNullOrWhiteSpace(petName)
            ? (normalizedSpecies == "Cat" ? "bé mèo" : normalizedSpecies == "Dog" ? "bé chó" : "thú cưng")
            : $"bé {petName}";

        var explanation = $"Dựa trên hồ sơ {subject} ({effectiveWeight:0.#}kg, ~{effectiveAge:0} tháng tuổi) và ghi chú chăm sóc, mô hình ML.NET dự đoán nhóm dịch vụ phù hợp nhất là \"{predictedCategoryName}\" (độ tin cậy {confidence:P0}).";

        return Ok(new MlRecommendResponse
        {
            PredictedCategorySlug = predictedSlug,
            PredictedCategoryName = predictedCategoryName,
            Confidence = confidence,
            Explanation = explanation,
            Recommendations = scored
        });
    }

    [HttpPost("predict-sentiment")]
    [AllowAnonymous]
    public ActionResult<MlSentimentResponse> PredictSentiment([FromBody] MlSentimentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return ErrorMessage(StatusCodes.Status400BadRequest, "Vui lòng nhập nội dung cần phân tích.");
        }

        return Ok(_mlService.PredictSentiment(request.Text.Trim()));
    }

    [HttpGet("status")]
    [Authorize(Roles = "Admin,Staff")]
    public ActionResult<MlStatusResponse> GetStatus()
    {
        return Ok(_mlService.GetStatus(_db));
    }

    [HttpPost("retrain")]
    [Authorize(Roles = "Admin,Staff")]
    public ActionResult<MlStatusResponse> Retrain()
    {
        return Ok(_mlService.Retrain(_db));
    }

    private static List<Service> PickMatchingServices(
        IEnumerable<Service> candidates,
        string normalizedQuery,
        int limit)
    {
        var queryTokens = ExtractMeaningfulTokens(normalizedQuery);
        return candidates
            .OrderByDescending(s =>
            {
                var text = PetCareMlService.NormalizeVietnamese($"{s.Name} {s.Description}");
                return queryTokens.Count(t => text.Contains(t, StringComparison.Ordinal));
            })
            .ThenByDescending(s => s.IsFeatured)
            .ThenBy(s => s.Price)
            .Take(limit)
            .ToList();
    }

    private static List<string> ExtractMeaningfulTokens(string normalized)
    {
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return [];
        }

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => t.Length >= 3)
            .Distinct()
            .ToList();
    }

    private static MlSuggestedServiceDto ToSuggestedDto(Service service) => new()
    {
        ServiceId = service.Id,
        Name = service.Name,
        CategoryName = service.Category?.Name ?? string.Empty,
        Price = service.Price,
        DurationMinutes = service.DurationMinutes,
        ImageUrl = service.ImageUrl ?? "/images/service-grooming.jpg"
    };
}
