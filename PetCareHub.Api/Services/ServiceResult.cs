namespace PetCareHub.Api.Services;

/// <summary>
/// Kết quả trả về từ lớp nghiệp vụ (Service) cho Controller.
/// Controller chỉ đọc StatusCode/Message để trả HTTP, không chứa nghiệp vụ.
/// </summary>
public class ServiceResult<T>
{
    public bool Success { get; private init; }
    public int StatusCode { get; private init; }
    public string? Message { get; private init; }
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data, int statusCode = StatusCodes.Status200OK)
        => new() { Success = true, StatusCode = statusCode, Data = data };

    public static ServiceResult<T> Fail(int statusCode, string message)
        => new() { Success = false, StatusCode = statusCode, Message = message };
}
