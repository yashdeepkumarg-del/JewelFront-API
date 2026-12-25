using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using JewelFront.Application.Interfaces;
using JewelFront.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace JewelFront.Infrastructure.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "JewelFront.Api";
    public string Audience { get; set; } = "JewelFront.Clients";
    public string SigningKey { get; set; } = "JewelFront-Dev-Only-Signing-Key-Change-In-Prod-2026!";
    public int ExpiryMinutes { get; set; } = 480;
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(
        User user,
        string roleName,
        IReadOnlyCollection<Guid> branchIds,
        IReadOnlyCollection<string> permissions)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_options.ExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, roleName),
            new("store_id", user.StoreId.ToString())
        };

        foreach (var branchId in branchIds)
            claims.Add(new Claim("branch_id", branchId.ToString()));

        foreach (var perm in permissions)
            claims.Add(new Claim("perm", perm));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
