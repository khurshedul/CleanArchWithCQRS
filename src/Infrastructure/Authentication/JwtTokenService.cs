using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace CleanArchWithCQRS.Infrastructure.Authentication;

public class JwtTokenService(IConfiguration config) : ITokenService
{
    private readonly JwtSettings _settings = config
        .GetRequiredSection("JwtSettings")
        .Get<JwtSettings>()!;

    public string GenerateAccessToken(User user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email.Value),
            new(JwtRegisteredClaimNames.Name,  user.FullName),
            new(ClaimTypes.Role,               user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
        };

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer:             _settings.Issuer,
            audience:           _settings.Audience,
            claims:             claims,
            expires:            DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    public Guid? ValidateRefreshToken(string token)
    {
        // Refresh token validation is done by checking against DB, not decoding JWT.
        // This method is a hook for future stateless refresh token support.
        return null;
    }
}

public record JwtSettings(
    string SecretKey,
    string Issuer,
    string Audience,
    int AccessTokenExpiryMinutes = 15,
    int RefreshTokenExpiryDays = 7);
