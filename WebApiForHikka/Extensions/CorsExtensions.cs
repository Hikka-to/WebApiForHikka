namespace WebApiForHikka.WebApi.Extensions;

public static class CorsExtensions
{
    public const string AllowAllOrigins = "AllowAllOrigins";
    public const string AllowSpecificOrigins = "AllowSpecificOrigins";

    public static IServiceCollection AddCorsPolicies(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy(AllowAllOrigins,
                builder =>
                {
                    builder
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });

            options.AddPolicy(AllowSpecificOrigins,
                builder =>
                {
                    builder
                        .WithOrigins(allowedOrigins)
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
        });

        return services;
    }
}