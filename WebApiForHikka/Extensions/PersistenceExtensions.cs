using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.WebApi.Extensions;

public static class PersistenceExtensions
{
    public static void AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString(AppSettingsStringConstants.DefaultConnection);
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        var modelsAssembly = typeof(IModel).Assembly;
        var enumTypes = modelsAssembly.GetTypes().Where(t =>
            (t.Namespace?.Contains("Enums") ?? false) && t.IsEnum).ToList();
        foreach (var enumType in enumTypes)
            dataSourceBuilder.MapEnum(enumType);
        var dataSource = dataSourceBuilder.Build();
        services.AddSingleton(dataSource);
        services.AddDbContext<HikkaDbContext>((sp, options) =>
        {
            options
                .UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>(), npgsqlOptions =>
                {
                    foreach (var enumType in enumTypes)
                        npgsqlOptions.MapEnum(enumType);
                });
        });
    }

    public static void InitMigration(this WebApplication app)
    {
        var autoMigrateSetting = app.Configuration.GetValue<bool?>("Database:AutoMigrateOnStartup");
        var shouldAutoMigrate = autoMigrateSetting ?? app.Environment.IsDevelopment();
        if (!shouldAutoMigrate)
            return;

        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<HikkaDbContext>();
        if (context.Database.IsRelational())
            context.Database.Migrate();
    }
}