using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WebApiForHikka.Domain.Models;

namespace WebApiForHikka.EfPersistence.Data;

public class HikkaDbContextFactory : IDesignTimeDbContextFactory<HikkaDbContext>
{
    private const string DefaultDesignTimeConnectionString =
        "Host=localhost;Port=5432;Database=hikka;Username=postgres;Password=postgres";

    public HikkaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            connectionString = DefaultDesignTimeConnectionString;

        var modelsAssembly = typeof(IModel).Assembly;
        var enumTypes = modelsAssembly.GetTypes().Where(t =>
            (t.Namespace?.Contains("Enums") ?? false) && t.IsEnum).ToList();

        var optionsBuilder = new DbContextOptionsBuilder<HikkaDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
        {
            foreach (var enumType in enumTypes)
                npgsqlOptions.MapEnum(enumType);
        });

        return new HikkaDbContext(optionsBuilder.Options);
    }
}
