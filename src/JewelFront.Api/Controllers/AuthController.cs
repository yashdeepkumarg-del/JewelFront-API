using System.Security.Claims;
using JewelFront.Application.DTOs;
using JewelFront.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelFront.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IJewelDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public AuthController(IJewelDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.IsActive, ct);

        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        var branchIds = user.UserBranches.Select(ub => ub.BranchId).ToList();
        var permissions = user.Role.RolePermissions.Select(rp => rp.Permission.Code).Distinct().OrderBy(x => x).ToList();
        var (token, expiresAt) = _jwt.GenerateToken(user, user.Role.Name, branchIds, permissions);

        return Ok(new LoginResponse(
            AccessToken: token,
            ExpiresAtUtc: expiresAt,
            User: new AuthUserDto(user.Id, user.StoreId, user.FullName, user.Email, user.Role.Name, branchIds, permissions)));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken ct)
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idStr, out var userId))
            return Unauthorized();

        var user = await _db.Users
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .Include(u => u.UserBranches)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);

        if (user is null) return NotFound();

        return Ok(new AuthUserDto(
            user.Id,
            user.StoreId,
            user.FullName,
            user.Email,
            user.Role.Name,
            user.UserBranches.Select(ub => ub.BranchId).ToList(),
            user.Role.RolePermissions.Select(rp => rp.Permission.Code).Distinct().OrderBy(x => x).ToList()));
    }
}
