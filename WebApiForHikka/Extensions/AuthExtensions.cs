using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.WebApi.Extensions;

public static class AuthExtensions
{
    public static void AddIdentity(this IServiceCollection services)
    {
        services.AddIdentity<User, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
            })
            .AddEntityFrameworkStores<HikkaDbContext>();
    }

    public static void AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtKey = configuration[AppSettingsStringConstants.JwtKey];
        if (string.IsNullOrWhiteSpace(jwtKey))
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' is missing or empty.");

        if (jwtKey.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' must not use a placeholder value.");

        var jwtKeyBytes = Encoding.UTF8.GetBytes(jwtKey);
        if (jwtKeyBytes.Length < 32)
            throw new InvalidOperationException(
                $"Configuration value '{AppSettingsStringConstants.JwtKey}' must be at least 32 UTF-8 bytes long.");

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration[AppSettingsStringConstants.JwtIssuer],
                    ValidAudience = configuration[AppSettingsStringConstants.JwtAudience],
                    IssuerSigningKey = new SymmetricSecurityKey(jwtKeyBytes)
                };
            });
    }
}