using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Constants.Shared;
using WebApiForHikka.Domain.Models;

namespace WebApiForHikka.SharedFunction.JwtTokenFactories;

public class JwtTokenFactory(
    IUserClaimsPrincipalFactory<User> claimsFactory
) : IJwtTokenFactory
{
    private static readonly JwtSecurityTokenHandler TokenHandler = new();

    public async Task<string?> GetJwtTokenAsync(User user, IConfiguration configuration)
    {
        var jwtKey = configuration[AppSettingsStringConstants.JwtKey];
        if (string.IsNullOrWhiteSpace(jwtKey))
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' is missing or empty.");

        if (jwtKey.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' must not use a placeholder value.");

        var key = Encoding.UTF8.GetBytes(jwtKey);
        if (key.Length < 32)
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' must be at least 32 UTF-8 bytes long.");

        var claimsPrincipal = await claimsFactory.CreateAsync(user);
        Claim[] claims =
        [
            ..claimsPrincipal.Claims,
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ];
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = configuration[AppSettingsStringConstants.JwtIssuer],
            Audience = configuration[AppSettingsStringConstants.JwtAudience],
            Expires = DateTime.UtcNow.AddDays(SharedNumberConstatnts.HowManyDayExpiresForJwt),
            SigningCredentials =
                new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = TokenHandler.CreateToken(tokenDescriptor);
        var tokenString = TokenHandler.WriteToken(token);

        return tokenString;
    }
}