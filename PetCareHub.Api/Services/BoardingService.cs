using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Repositories;

namespace PetCareHub.Api.Services;

/// <summary>
/// Lớp nghiệp vụ Khách sạn thú cưng: kiểm tra ngày, trùng phòng, loại phòng theo thú cưng,
/// luồng trạng thái lượt lưu trú. Truy cập dữ liệu hoàn toàn qua Repository.
/// </summary>
public class BoardingService : IBoardingService
{
    public static readonly string[] RoomTypes = ["Chó nhỏ", "Chó lớn", "Mèo"];
    public const int MaxNights = 30;
    public const decimal SmallDogMaxWeightKg = 10m;

    private readonly IPetRoomRepository _rooms;
    private readonly IBoardingRepository _boardings;
    private readonly IInvoiceService _invoices;

    public BoardingService(IPetRoomRepository rooms, IBoardingRepository boardings, IInvoiceService invoices)
    {
        _rooms = rooms;
        _boardings = boardings;
        _invoices = invoices;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // ===================== PHÒNG =====================

    public async Task<List<PetRoomDto>> GetRoomsAsync(string? roomType, bool includeInactive, CancellationToken cancellationToken)
    {
        var rooms = await _rooms.GetAllAsync(roomType, includeInactive, cancellationToken);
        var busyToday = await _boardings.GetBusyRoomIdsAsync(Today, Today.AddDays(1), null, cancellationToken);
        return rooms.Select(r => ToRoomDto(r, busyToday.Contains(r.Id))).ToList();
    }

    public async Task<ServiceResult<PetRoomDto>> GetRoomByIdAsync(int id, CancellationToken cancellationToken)
    {
        var room = await _rooms.GetByIdAsync(id, cancellationToken);
        if (room is null)
        {
            return ServiceResult<PetRoomDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy phòng.");
        }

        var busyToday = await _boardings.GetBusyRoomIdsAsync(Today, Today.AddDays(1), null, cancellationToken);
        return ServiceResult<PetRoomDto>.Ok(ToRoomDto(room, busyToday.Contains(room.Id)));
    }

    public async Task<ServiceResult<List<PetRoomDto>>> GetAvailableRoomsAsync(
        DateOnly? checkIn, DateOnly? checkOut, int? petId, CancellationToken cancellationToken)
    {
        if (!checkIn.HasValue || !checkOut.HasValue)
        {
            return ServiceResult<List<PetRoomDto>>.Fail(StatusCodes.Status400BadRequest, "Vui lòng truyền checkIn và checkOut (YYYY-MM-DD).");
        }

        var dateError = ValidateDates(checkIn.Value, checkOut.Value);
        if (dateError is not null)
        {
            return ServiceResult<List<PetRoomDto>>.Fail(StatusCodes.Status400BadRequest, dateError);
        }

        Pet? pet = null;
        if (petId.HasValue)
        {
            pet = await _boardings.GetPetAsync(petId.Value, cancellationToken);
            if (pet is null)
            {
                return ServiceResult<List<PetRoomDto>>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
            }
        }

        var rooms = await _rooms.GetAllAsync(null, false, cancellationToken);
        var busy = await _boardings.GetBusyRoomIdsAsync(checkIn.Value, checkOut.Value, null, cancellationToken);

        var available = rooms
            .Where(r => r.Status == "Available" && !busy.Contains(r.Id))
            .Where(r => pet is null || CheckRoomFitsPet(r, pet) is null)
            .Select(r => ToRoomDto(r, false))
            .ToList();

        return ServiceResult<List<PetRoomDto>>.Ok(available);
    }

    public async Task<ServiceResult<PetRoomDto>> CreateRoomAsync(CreatePetRoomRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _rooms.CodeExistsAsync(code, null, cancellationToken))
        {
            return ServiceResult<PetRoomDto>.Fail(StatusCodes.Status409Conflict, $"Mã phòng '{code}' đã tồn tại.");
        }

        var room = new PetRoom
        {
            Code = code,
            Name = request.Name.Trim(),
            RoomType = request.RoomType,
            PricePerNight = request.PricePerNight,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            Status = request.Status,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _rooms.AddAsync(room, cancellationToken);
        await _rooms.SaveChangesAsync(cancellationToken);
        return ServiceResult<PetRoomDto>.Ok(ToRoomDto(room, false), StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<PetRoomDto>> UpdateRoomAsync(int id, CreatePetRoomRequest request, CancellationToken cancellationToken)
    {
        var room = await _rooms.GetByIdAsync(id, cancellationToken);
        if (room is null)
        {
            return ServiceResult<PetRoomDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy phòng.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _rooms.CodeExistsAsync(code, id, cancellationToken))
        {
            return ServiceResult<PetRoomDto>.Fail(StatusCodes.Status409Conflict, $"Mã phòng '{code}' đã tồn tại.");
        }

        room.Code = code;
        room.Name = request.Name.Trim();
        room.RoomType = request.RoomType;
        room.PricePerNight = request.PricePerNight;
        room.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        room.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        room.Status = request.Status;
        room.IsActive = request.IsActive;

        await _rooms.SaveChangesAsync(cancellationToken);
        return ServiceResult<PetRoomDto>.Ok(ToRoomDto(room, false));
    }

    public async Task<ServiceResult<bool>> DeleteRoomAsync(int id, CancellationToken cancellationToken)
    {
        var room = await _rooms.GetByIdAsync(id, cancellationToken);
        if (room is null)
        {
            return ServiceResult<bool>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy phòng.");
        }

        if (await _rooms.HasBoardingsAsync(id, cancellationToken))
        {
            return ServiceResult<bool>.Fail(StatusCodes.Status409Conflict,
                "Phòng đã có lịch sử lưu trú, không thể xóa. Hãy chuyển sang ngừng hoạt động.");
        }

        _rooms.Remove(room);
        await _rooms.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    // ===================== LƯỢT LƯU TRÚ =====================

    public async Task<PagedResult<BoardingDto>> GetBoardingsAsync(
        int userId, bool isStaff, string? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _boardings.GetPagedAsync(
            isStaff ? null : userId, status, search, page, pageSize, cancellationToken);

        return new PagedResult<BoardingDto>
        {
            Items = items.Select(ToBoardingDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<ServiceResult<BoardingDto>> GetBoardingByIdAsync(int id, int userId, bool isStaff, CancellationToken cancellationToken)
    {
        var boarding = await _boardings.GetDetailAsync(id, cancellationToken);
        if (boarding is null)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy lượt lưu trú.");
        }

        if (!isStaff && boarding.CustomerId != userId)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status403Forbidden, "Bạn không có quyền xem lượt lưu trú này.");
        }

        return ServiceResult<BoardingDto>.Ok(ToBoardingDto(boarding));
    }

    public async Task<ServiceResult<BoardingDto>> CreateBoardingAsync(
        CreateBoardingRequest request, int userId, bool isStaff, CancellationToken cancellationToken)
    {
        var dateError = ValidateDates(request.CheckInDate, request.CheckOutDate);
        if (dateError is not null)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest, dateError);
        }

        var pet = await _boardings.GetPetAsync(request.PetId, cancellationToken);
        if (pet is null || !pet.IsActive)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy thú cưng.");
        }

        if (!isStaff && pet.OwnerId != userId)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status403Forbidden, "Bạn chỉ có thể đặt phòng cho thú cưng của mình.");
        }

        var room = await _rooms.GetByIdAsync(request.RoomId, cancellationToken);
        if (room is null || !room.IsActive)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy phòng.");
        }

        if (room.Status != "Available")
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest, $"Phòng {room.Code} đang bảo trì, vui lòng chọn phòng khác.");
        }

        var fitError = CheckRoomFitsPet(room, pet);
        if (fitError is not null)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest, fitError);
        }

        var busy = await _boardings.GetBusyRoomIdsAsync(request.CheckInDate, request.CheckOutDate, null, cancellationToken);
        if (busy.Contains(room.Id))
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status409Conflict, $"Phòng {room.Code} đã có khách trong khoảng ngày đã chọn.");
        }

        if (await _boardings.PetHasOverlapAsync(pet.Id, request.CheckInDate, request.CheckOutDate, null, cancellationToken))
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status409Conflict, $"Bé {pet.Name} đã có lượt lưu trú khác trùng ngày.");
        }

        var nights = request.CheckOutDate.DayNumber - request.CheckInDate.DayNumber;
        var boarding = new Boarding
        {
            BoardingCode = await GenerateBoardingCodeAsync(request.CheckInDate, cancellationToken),
            CustomerId = pet.OwnerId,
            PetId = pet.Id,
            RoomId = room.Id,
            CheckInDate = request.CheckInDate,
            CheckOutDate = request.CheckOutDate,
            Nights = nights,
            PricePerNight = room.PricePerNight,
            TotalPrice = room.PricePerNight * nights,
            Status = "Pending",
            CustomerNotes = string.IsNullOrWhiteSpace(request.CustomerNotes) ? null : request.CustomerNotes.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _boardings.AddAsync(boarding, cancellationToken);
        await _boardings.SaveChangesAsync(cancellationToken);

        var created = await _boardings.GetDetailAsync(boarding.Id, cancellationToken);
        return ServiceResult<BoardingDto>.Ok(ToBoardingDto(created!), StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<BoardingDto>> UpdateStatusAsync(
        int id, UpdateBoardingStatusRequest request, int userId, bool isStaff, CancellationToken cancellationToken)
    {
        var boarding = await _boardings.GetByIdAsync(id, cancellationToken);
        if (boarding is null)
        {
            return ServiceResult<BoardingDto>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy lượt lưu trú.");
        }

        if (!isStaff)
        {
            // Khách hàng chỉ được hủy lượt lưu trú của mình khi chưa nhận phòng
            if (boarding.CustomerId != userId)
            {
                return ServiceResult<BoardingDto>.Fail(StatusCodes.Status403Forbidden, "Bạn không có quyền cập nhật lượt lưu trú này.");
            }

            if (request.Status != "Cancelled" || boarding.Status is not ("Pending" or "Confirmed"))
            {
                return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest,
                    "Khách hàng chỉ có thể hủy lượt lưu trú đang chờ xác nhận hoặc đã xác nhận.");
            }
        }
        else
        {
            var isAllowed = (boarding.Status, request.Status) switch
            {
                ("Pending", "Confirmed" or "Cancelled") => true,
                ("Confirmed", "CheckedIn" or "Cancelled") => true,
                ("CheckedIn", "CheckedOut") => true,
                _ => false
            };

            if (!isAllowed)
            {
                return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest,
                    $"Không thể chuyển trạng thái từ '{boarding.Status}' sang '{request.Status}'.");
            }

            if (request.Status == "CheckedIn" && Today < boarding.CheckInDate)
            {
                return ServiceResult<BoardingDto>.Fail(StatusCodes.Status400BadRequest,
                    $"Chưa tới ngày nhận phòng ({boarding.CheckInDate:dd/MM/yyyy}).");
            }

            if (request.StaffNotes is not null)
            {
                boarding.StaffNotes = string.IsNullOrWhiteSpace(request.StaffNotes) ? null : request.StaffNotes.Trim();
            }
        }

        boarding.Status = request.Status;
        if (request.Status == "CheckedIn") boarding.ActualCheckInAt = DateTime.UtcNow;
        if (request.Status == "CheckedOut") boarding.ActualCheckOutAt = DateTime.UtcNow;
        boarding.UpdatedAt = DateTime.UtcNow;

        await _boardings.SaveChangesAsync(cancellationToken);

        // Trả phòng xong thì tự sinh hóa đơn chờ thanh toán (gọi lại không tạo trùng)
        if (boarding.Status == "CheckedOut")
        {
            await _invoices.CreateForBoardingAsync(boarding.Id, cancellationToken);
        }

        var updated = await _boardings.GetDetailAsync(id, cancellationToken);
        return ServiceResult<BoardingDto>.Ok(ToBoardingDto(updated!));
    }

    // ===================== QUY TẮC NGHIỆP VỤ =====================

    private static string? ValidateDates(DateOnly checkIn, DateOnly checkOut)
    {
        if (checkIn < Today)
        {
            return "Ngày nhận phòng không được ở quá khứ.";
        }

        if (checkOut <= checkIn)
        {
            return "Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm.";
        }

        if (checkOut.DayNumber - checkIn.DayNumber > MaxNights)
        {
            return $"Mỗi lượt lưu trú tối đa {MaxNights} đêm.";
        }

        return null;
    }

    // Mèo ở phòng Mèo; Chó ở phòng Chó (chó trên 10kg bắt buộc phòng Chó lớn); loài khác ở phòng bất kỳ
    private static string? CheckRoomFitsPet(PetRoom room, Pet pet)
    {
        return pet.Species switch
        {
            "Mèo" when room.RoomType != "Mèo" =>
                $"Phòng {room.Code} dành cho {room.RoomType}, không phù hợp với mèo.",
            "Chó" when room.RoomType == "Mèo" =>
                $"Phòng {room.Code} dành cho mèo, không phù hợp với chó.",
            "Chó" when room.RoomType == "Chó nhỏ" && pet.WeightKg > SmallDogMaxWeightKg =>
                $"Bé {pet.Name} nặng {pet.WeightKg:0.#}kg, cần phòng Chó lớn (phòng Chó nhỏ tối đa {SmallDogMaxWeightKg:0}kg).",
            _ => null
        };
    }

    private async Task<string> GenerateBoardingCodeAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var prefix = $"BD-{date:yyyyMMdd}-";
        var codes = await _boardings.GetCodesWithPrefixAsync(prefix, cancellationToken);

        var maxSeq = 0;
        foreach (var code in codes)
        {
            if (code.Length > prefix.Length && int.TryParse(code[prefix.Length..], out var seq) && seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        return $"{prefix}{maxSeq + 1:D3}";
    }

    private static PetRoomDto ToRoomDto(PetRoom r, bool isBookedToday) => new()
    {
        Id = r.Id,
        Code = r.Code,
        Name = r.Name,
        RoomType = r.RoomType,
        PricePerNight = r.PricePerNight,
        Description = r.Description,
        ImageUrl = r.ImageUrl,
        Status = r.Status,
        IsActive = r.IsActive,
        IsBookedToday = isBookedToday
    };

    private static BoardingDto ToBoardingDto(Boarding b) => new()
    {
        Id = b.Id,
        BoardingCode = b.BoardingCode,
        CustomerId = b.CustomerId,
        CustomerName = b.Customer?.FullName ?? string.Empty,
        CustomerPhone = b.Customer?.Phone,
        PetId = b.PetId,
        PetName = b.Pet?.Name ?? string.Empty,
        PetSpecies = b.Pet?.Species ?? string.Empty,
        RoomId = b.RoomId,
        RoomCode = b.Room?.Code ?? string.Empty,
        RoomName = b.Room?.Name ?? string.Empty,
        RoomType = b.Room?.RoomType ?? string.Empty,
        CheckInDate = b.CheckInDate,
        CheckOutDate = b.CheckOutDate,
        Nights = b.Nights,
        PricePerNight = b.PricePerNight,
        TotalPrice = b.TotalPrice,
        Status = b.Status,
        CustomerNotes = b.CustomerNotes,
        StaffNotes = b.StaffNotes,
        ActualCheckInAt = b.ActualCheckInAt,
        ActualCheckOutAt = b.ActualCheckOutAt,
        CreatedAt = b.CreatedAt,
        UpdatedAt = b.UpdatedAt
    };
}
