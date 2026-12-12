using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PetCareHub.AppWeb.Models;

namespace PetCareHub.AppWeb.Services;

public class ApiResult<T>
{
    public bool Success { get; set; }
    public HttpStatusCode StatusCode { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
}

public partial class PetCareApiClient
{
    public const string SessionTokenKey = "PCH_JWT_TOKEN";
    public const string SessionUserKey = "PCH_USER_JSON";
    public const string SessionRoleKey = "PCH_USER_ROLE";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PetCareApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    public string ApiBaseUrl => _http.BaseAddress?.ToString().TrimEnd('/') ?? "http://localhost:5201";

    public string? GetToken() => _httpContextAccessor.HttpContext?.Session.GetString(SessionTokenKey);

    public UserProfileDto? GetCurrentUser()
    {
        var json = _httpContextAccessor.HttpContext?.Session.GetString(SessionUserKey);
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<UserProfileDto>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public void SetSessionAuth(AuthResponse auth)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null) return;
        session.SetString(SessionTokenKey, auth.Token);
        session.SetString(SessionUserKey, JsonSerializer.Serialize(auth.User, JsonOptions));
        session.SetString(SessionRoleKey, auth.User.Role);
    }

    public void UpdateSessionUser(UserProfileDto user)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null) return;
        session.SetString(SessionUserKey, JsonSerializer.Serialize(user, JsonOptions));
        session.SetString(SessionRoleKey, user.Role);
    }

    public void ClearSessionAuth()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null) return;
        session.Remove(SessionTokenKey);
        session.Remove(SessionUserKey);
        session.Remove(SessionRoleKey);
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body = null, bool useAuth = true)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (useAuth)
            {
                var token = GetToken();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }

            if (body is not null)
            {
                var payload = JsonSerializer.Serialize(body, JsonOptions);
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            }

            using var response = await _http.SendAsync(request);
            var raw = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                if (typeof(T) == typeof(bool))
                {
                    return new ApiResult<T>
                    {
                        Success = true,
                        StatusCode = response.StatusCode,
                        Data = (T)(object)true
                    };
                }

                if (string.IsNullOrWhiteSpace(raw))
                {
                    return new ApiResult<T>
                    {
                        Success = true,
                        StatusCode = response.StatusCode,
                        Data = default
                    };
                }

                var data = JsonSerializer.Deserialize<T>(raw, JsonOptions);
                return new ApiResult<T>
                {
                    Success = true,
                    StatusCode = response.StatusCode,
                    Data = data
                };
            }

            var err = ExtractErrorMessage(raw, response.StatusCode);
            return new ApiResult<T>
            {
                Success = false,
                StatusCode = response.StatusCode,
                ErrorMessage = err
            };
        }
        catch (Exception ex)
        {
            return new ApiResult<T>
            {
                Success = false,
                StatusCode = HttpStatusCode.ServiceUnavailable,
                ErrorMessage = $"Không thể kết nối đến máy chủ API ({ex.Message})."
            };
        }
    }

    private static string ExtractErrorMessage(string raw, HttpStatusCode statusCode)
    {
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                if (root.TryGetProperty("message", out var msgProp) && msgProp.ValueKind == JsonValueKind.String)
                {
                    return msgProp.GetString() ?? "Yêu cầu không hợp lệ.";
                }
                if (root.TryGetProperty("title", out var titleProp) && titleProp.ValueKind == JsonValueKind.String)
                {
                    if (root.TryGetProperty("errors", out var errorsProp) && errorsProp.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in errorsProp.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == JsonValueKind.Array && prop.Value.GetArrayLength() > 0)
                            {
                                return prop.Value[0].GetString() ?? titleProp.GetString() ?? "Dữ liệu không hợp lệ.";
                            }
                        }
                    }
                    return titleProp.GetString() ?? "Dữ liệu không hợp lệ.";
                }
            }
            catch
            {
                // fallback below
            }
        }

        return statusCode switch
        {
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc thông tin chưa chính xác.",
            HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
            HttpStatusCode.NotFound => "Không tìm thấy dữ liệu yêu cầu.",
            HttpStatusCode.Conflict => "Dữ liệu bị trùng hoặc xung đột lịch.",
            _ => $"Lỗi máy chủ ({(int)statusCode})."
        };
    }

    // Health
    public Task<ApiResult<HealthStatusDto>> GetHealthAsync() =>
        SendAsync<HealthStatusDto>(HttpMethod.Get, "/api/health", useAuth: false);

    // Auth
    public Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest req) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "/api/auth/login", req, useAuth: false);

    public Task<ApiResult<AuthResponse>> RegisterAsync(RegisterRequest req) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "/api/auth/register", req, useAuth: false);

    public Task<ApiResult<UserProfileDto>> GetMeAsync() =>
        SendAsync<UserProfileDto>(HttpMethod.Get, "/api/auth/me");

    public Task<ApiResult<UserProfileDto>> UpdateProfileAsync(UpdateProfileRequest req) =>
        SendAsync<UserProfileDto>(HttpMethod.Put, "/api/auth/profile", req);

    // Categories
    public Task<ApiResult<List<CategoryDto>>> GetCategoriesAsync(bool includeInactive = false) =>
        SendAsync<List<CategoryDto>>(HttpMethod.Get, $"/api/categories?includeInactive={includeInactive.ToString().ToLowerInvariant()}", useAuth: false);

    public Task<ApiResult<CategoryDto>> CreateCategoryAsync(CreateCategoryRequest req) =>
        SendAsync<CategoryDto>(HttpMethod.Post, "/api/categories", req);

    public Task<ApiResult<CategoryDto>> UpdateCategoryAsync(int id, CreateCategoryRequest req) =>
        SendAsync<CategoryDto>(HttpMethod.Put, $"/api/categories/{id}", req);

    public Task<ApiResult<bool>> DeleteCategoryAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/categories/{id}");

    // Services
    public Task<ApiResult<PagedResult<ServiceDto>>> GetServicesAsync(
        int? categoryId = null,
        string? petType = null,
        string? search = null,
        bool? featured = null,
        bool includeInactive = false,
        string? sort = null,
        int page = 1,
        int pageSize = 12)
    {
        var query = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}",
            $"includeInactive={includeInactive.ToString().ToLowerInvariant()}"
        };
        if (categoryId.HasValue) query.Add($"categoryId={categoryId.Value}");
        if (!string.IsNullOrWhiteSpace(petType)) query.Add($"petType={Uri.EscapeDataString(petType)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        if (featured.HasValue) query.Add($"featured={featured.Value.ToString().ToLowerInvariant()}");
        if (!string.IsNullOrWhiteSpace(sort)) query.Add($"sort={Uri.EscapeDataString(sort)}");

        return SendAsync<PagedResult<ServiceDto>>(HttpMethod.Get, "/api/services?" + string.Join("&", query), useAuth: false);
    }

    public Task<ApiResult<ServiceDetailDto>> GetServiceByIdAsync(int id) =>
        SendAsync<ServiceDetailDto>(HttpMethod.Get, $"/api/services/{id}", useAuth: false);

    public Task<ApiResult<ServiceDto>> CreateServiceAsync(CreateServiceRequest req) =>
        SendAsync<ServiceDto>(HttpMethod.Post, "/api/services", req);

    public Task<ApiResult<ServiceDto>> UpdateServiceAsync(int id, CreateServiceRequest req) =>
        SendAsync<ServiceDto>(HttpMethod.Put, $"/api/services/{id}", req);

    public Task<ApiResult<bool>> DeleteServiceAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/services/{id}");

    // Pets
    public Task<ApiResult<List<PetDto>>> GetPetsAsync(string? species = null, string? search = null)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(species)) query.Add($"species={Uri.EscapeDataString(species)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        var qs = query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;
        return SendAsync<List<PetDto>>(HttpMethod.Get, "/api/pets" + qs);
    }

    public Task<ApiResult<PetDetailDto>> GetPetByIdAsync(int id) =>
        SendAsync<PetDetailDto>(HttpMethod.Get, $"/api/pets/{id}");

    public Task<ApiResult<PetDto>> CreatePetAsync(CreatePetRequest req) =>
        SendAsync<PetDto>(HttpMethod.Post, "/api/pets", req);

    public Task<ApiResult<PetDto>> UpdatePetAsync(int id, UpdatePetRequest req) =>
        SendAsync<PetDto>(HttpMethod.Put, $"/api/pets/{id}", req);

    public Task<ApiResult<bool>> DeletePetAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/pets/{id}");

    // Appointments
    public Task<ApiResult<PagedResult<AppointmentDto>>> GetAppointmentsAsync(
        string? status = null,
        string? date = null,
        string? search = null,
        int page = 1,
        int pageSize = 20)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(date)) query.Add($"date={Uri.EscapeDataString(date)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        return SendAsync<PagedResult<AppointmentDto>>(HttpMethod.Get, "/api/appointments?" + string.Join("&", query));
    }

    public Task<ApiResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(string date, int? staffId = null)
    {
        var path = $"/api/appointments/available-slots?date={Uri.EscapeDataString(date)}";
        if (staffId.HasValue) path += $"&staffId={staffId.Value}";
        return SendAsync<List<AvailableSlotDto>>(HttpMethod.Get, path, useAuth: false);
    }

    public Task<ApiResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest req) =>
        SendAsync<AppointmentDto>(HttpMethod.Post, "/api/appointments", req);

    public Task<ApiResult<AppointmentDto>> UpdateAppointmentAsync(int id, UpdateAppointmentRequest req) =>
        SendAsync<AppointmentDto>(HttpMethod.Put, $"/api/appointments/{id}", req);

    public Task<ApiResult<AppointmentDto>> UpdateAppointmentStatusAsync(int id, UpdateAppointmentStatusRequest req) =>
        SendAsync<AppointmentDto>(HttpMethod.Patch, $"/api/appointments/{id}/status", req);

    public Task<ApiResult<bool>> DeleteAppointmentAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/appointments/{id}");

    // Health Records
    public Task<ApiResult<List<HealthRecordDto>>> GetHealthRecordsAsync(int? petId = null, string? recordType = null, bool upcomingOnly = false)
    {
        var query = new List<string> { $"upcomingOnly={upcomingOnly.ToString().ToLowerInvariant()}" };
        if (petId.HasValue) query.Add($"petId={petId.Value}");
        if (!string.IsNullOrWhiteSpace(recordType)) query.Add($"recordType={Uri.EscapeDataString(recordType)}");
        return SendAsync<List<HealthRecordDto>>(HttpMethod.Get, "/api/health-records?" + string.Join("&", query));
    }

    public Task<ApiResult<HealthRecordDto>> CreateHealthRecordAsync(CreateHealthRecordRequest req) =>
        SendAsync<HealthRecordDto>(HttpMethod.Post, "/api/health-records", req);

    public Task<ApiResult<HealthRecordDto>> UpdateHealthRecordAsync(int id, UpdateHealthRecordRequest req) =>
        SendAsync<HealthRecordDto>(HttpMethod.Put, $"/api/health-records/{id}", req);

    public Task<ApiResult<bool>> DeleteHealthRecordAsync(int id) =>
        SendAsync<bool>(HttpMethod.Delete, $"/api/health-records/{id}");

    // Reviews
    public Task<ApiResult<List<ReviewDto>>> GetReviewsAsync(int? serviceId = null)
    {
        var path = serviceId.HasValue ? $"/api/reviews?serviceId={serviceId.Value}" : "/api/reviews";
        return SendAsync<List<ReviewDto>>(HttpMethod.Get, path, useAuth: false);
    }

    public Task<ApiResult<ReviewDto>> CreateReviewAsync(CreateReviewRequest req) =>
        SendAsync<ReviewDto>(HttpMethod.Post, "/api/reviews", req);

    // Users
    public Task<ApiResult<List<StaffSummaryDto>>> GetStaffAsync() =>
        SendAsync<List<StaffSummaryDto>>(HttpMethod.Get, "/api/users/staff", useAuth: false);

    public Task<ApiResult<List<UserListDto>>> GetUsersAsync(string? role = null, string? search = null)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(role)) query.Add($"role={Uri.EscapeDataString(role)}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        var qs = query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;
        return SendAsync<List<UserListDto>>(HttpMethod.Get, "/api/users" + qs);
    }

    public Task<ApiResult<UserListDto>> UpdateUserRoleAsync(int id, UpdateUserRoleRequest req) =>
        SendAsync<UserListDto>(HttpMethod.Patch, $"/api/users/{id}/role", req);

    // Dashboard
    public Task<ApiResult<DashboardSummaryDto>> GetDashboardSummaryAsync() =>
        SendAsync<DashboardSummaryDto>(HttpMethod.Get, "/api/dashboard/summary");

    // Machine Learning (ML.NET)
    public Task<ApiResult<MlChatResponse>> SendChatAsync(MlChatRequest req) =>
        SendAsync<MlChatResponse>(HttpMethod.Post, "/api/ml/chat", req, useAuth: false);

    public Task<ApiResult<MlRecommendResponse>> RecommendServicesAsync(MlRecommendRequest req) =>
        SendAsync<MlRecommendResponse>(HttpMethod.Post, "/api/ml/recommend-services", req, useAuth: false);

    public Task<ApiResult<MlSentimentResponse>> PredictSentimentAsync(MlSentimentRequest req) =>
        SendAsync<MlSentimentResponse>(HttpMethod.Post, "/api/ml/predict-sentiment", req, useAuth: false);

    public Task<ApiResult<MlStatusResponse>> GetMlStatusAsync() =>
        SendAsync<MlStatusResponse>(HttpMethod.Get, "/api/ml/status");

    public Task<ApiResult<MlStatusResponse>> RetrainMlModelsAsync() =>
        SendAsync<MlStatusResponse>(HttpMethod.Post, "/api/ml/retrain");
}
