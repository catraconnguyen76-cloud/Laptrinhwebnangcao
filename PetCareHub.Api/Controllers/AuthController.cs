using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Auth;
using PetCareHub.Api.Data;
using PetCareHub.Api.DTOs;
using PetCareHub.Api.Models;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly PetCareDbContext _db;
    private readonly JwtTokenService _tokenService;

    public AuthController(PetCareDbContext db, JwtTokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.AnyAsync(
            u => u.Email.ToLower() == normalizedEmail,
            cancellationToken);

        if (exists)
        {
            return ErrorMessage(StatusCodes.Status409Conflict, "Email đã được đăng ký.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "Customer",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = _tokenService.GenerateToken(user);
        return StatusCode(StatusCodes.Status201Created, new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = DtoMapper.ToProfileDto(user)
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Email.ToLower() == normalizedEmail,
            cancellationToken);

        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return ErrorMessage(StatusCodes.Status401Unauthorized, "Email hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
        }

        var (token, expiresAt) = _tokenService.GenerateToken(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = DtoMapper.ToProfileDto(user)
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken)
    {
        var userId = TryGetCurrentUserId();
        if (!userId.HasValue)
        {
            return ErrorMessage(StatusCodes.Status401Unauthorized, "Phiên đăng nhập không hợp lệ.");
        }

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId.Value && u.IsActive, cancellationToken);

        if (user is null)
        {
            return ErrorMessage(StatusCodes.Status401Unauthorized, "Tài khoản không tồn tại hoặc đã bị khóa.");
        }

        return Ok(DtoMapper.ToProfileDto(user));
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = TryGetCurrentUserId();
        if (!userId.HasValue)
        {
            return ErrorMessage(StatusCodes.Status401Unauthorized, "Phiên đăng nhập không hợp lệ.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Id == userId.Value && u.IsActive,
            cancellationToken);

        if (user is null)
        {
            return ErrorMessage(StatusCodes.Status401Unauthorized, "Tài khoản không tồn tại hoặc đã bị khóa.");
        }

        user.FullName = request.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        user.Specialization = string.IsNullOrWhiteSpace(request.Specialization) ? null : request.Specialization.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(DtoMapper.ToProfileDto(user));
    }
}
