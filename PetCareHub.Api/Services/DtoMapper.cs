using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Services;

public static partial class DtoMapper
{
    public static UserProfileDto ToProfileDto(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Phone = user.Phone,
        Role = user.Role,
        AvatarUrl = user.AvatarUrl,
        Specialization = user.Specialization,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt
    };

    public static ServiceDto ToServiceDto(Service service) => new()
    {
        Id = service.Id,
        CategoryId = service.CategoryId,
        CategoryName = service.Category?.Name ?? string.Empty,
        Name = service.Name,
        Description = service.Description,
        Price = service.Price,
        DurationMinutes = service.DurationMinutes,
        PetTypeTarget = service.PetTypeTarget,
        ImageUrl = service.ImageUrl,
        IsFeatured = service.IsFeatured,
        IsActive = service.IsActive,
        AverageRating = service.Reviews.Count > 0
            ? Math.Round(service.Reviews.Average(r => (double)r.Rating), 1)
            : 0,
        ReviewCount = service.Reviews.Count,
        CreatedAt = service.CreatedAt
    };

    public static PetDto ToPetDto(Pet pet) => new()
    {
        Id = pet.Id,
        OwnerId = pet.OwnerId,
        OwnerName = pet.Owner?.FullName ?? string.Empty,
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        Gender = pet.Gender,
        BirthDate = pet.BirthDate,
        WeightKg = pet.WeightKg,
        Color = pet.Color,
        MedicalNotes = pet.MedicalNotes,
        AvatarUrl = pet.AvatarUrl,
        IsActive = pet.IsActive,
        CreatedAt = pet.CreatedAt
    };

    public static AppointmentDto ToAppointmentDto(Appointment appointment) => new()
    {
        Id = appointment.Id,
        BookingCode = appointment.BookingCode,
        CustomerId = appointment.CustomerId,
        CustomerName = appointment.Customer?.FullName ?? string.Empty,
        CustomerPhone = appointment.Customer?.Phone,
        PetId = appointment.PetId,
        PetName = appointment.Pet?.Name ?? string.Empty,
        PetSpecies = appointment.Pet?.Species ?? string.Empty,
        StaffId = appointment.StaffId,
        StaffName = appointment.Staff?.FullName,
        AppointmentDate = appointment.AppointmentDate,
        TimeSlot = appointment.TimeSlot,
        TotalDurationMinutes = appointment.TotalDurationMinutes,
        TotalPrice = appointment.TotalPrice,
        Status = appointment.Status,
        CustomerNotes = appointment.CustomerNotes,
        StaffNotes = appointment.StaffNotes,
        HasReview = appointment.Review is not null,
        CreatedAt = appointment.CreatedAt,
        UpdatedAt = appointment.UpdatedAt,
        Items = appointment.Items
            .OrderBy(i => i.Id)
            .Select(i => new AppointmentItemDto
            {
                Id = i.Id,
                ServiceId = i.ServiceId,
                ServiceName = i.Service?.Name ?? string.Empty,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                DurationMinutes = i.DurationMinutes
            })
            .ToList()
    };

    public static HealthRecordDto ToHealthRecordDto(HealthRecord record) => new()
    {
        Id = record.Id,
        PetId = record.PetId,
        PetName = record.Pet?.Name ?? string.Empty,
        PetSpecies = record.Pet?.Species ?? string.Empty,
        OwnerName = record.Pet?.Owner?.FullName ?? string.Empty,
        AppointmentId = record.AppointmentId,
        StaffId = record.StaffId,
        StaffName = record.Staff?.FullName,
        RecordType = record.RecordType,
        Title = record.Title,
        Diagnosis = record.Diagnosis,
        Treatment = record.Treatment,
        WeightKg = record.WeightKg,
        NextDueDate = record.NextDueDate,
        RecordedAt = record.RecordedAt
    };

    public static ReviewDto ToReviewDto(Review review) => new()
    {
        Id = review.Id,
        AppointmentId = review.AppointmentId,
        CustomerId = review.CustomerId,
        CustomerName = review.Customer?.FullName ?? string.Empty,
        ServiceId = review.ServiceId,
        ServiceName = review.Service?.Name ?? string.Empty,
        Rating = review.Rating,
        Comment = review.Comment,
        CreatedAt = review.CreatedAt
    };

    public static string GenerateSlug(string input)
    {
        var normalized = input.Trim().ToLowerInvariant()
            .Replace('đ', 'd')
            .Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var ascii = sb.ToString().Normalize(NormalizationForm.FormC);
        var slug = NonAlphaNumRegex().Replace(ascii, "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? $"category-{Guid.NewGuid():N}"[..17] : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphaNumRegex();
}
