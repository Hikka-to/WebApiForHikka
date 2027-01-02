using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.ServiceDefaults;
using WebApiForHikka.WebApi.Extensions;

namespace WebApiForHikka.Test.Infrastructure;

public class DesignTimeAndHealthTest
{
    [Fact]
    public void HikkaDbContextFactory_CreateDbContext_BuildsValidModelCleanly()
    {
        var factory = new HikkaDbContextFactory();

        using var context = factory.CreateDbContext([]);

        context.Should().NotBeNull();
        context.Database.ProviderName.Should().Be("Npgsql.EntityFrameworkCore.PostgreSQL");

        var model = context.Model;
        model.FindEntityType(typeof(Anime)).Should().NotBeNull();
        model.FindEntityType(typeof(Episode)).Should().NotBeNull();
        model.FindEntityType(typeof(Tag)).Should().NotBeNull();
        model.FindEntityType(typeof(User)).Should().NotBeNull();
    }

    [Fact]
    public void MapDefaultEndpoints_InProduction_MapsHealthAndAliveWithoutPrometheus()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.AddServiceDefaults();

        var app = builder.Build();
        app.MapDefaultEndpoints();

        var routePatterns = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText)
            .ToList();

        routePatterns.Should().Contain("/health");
        routePatterns.Should().Contain("/alive");
        routePatterns.Should().NotContain("/metrics");
    }

    [Fact]
    public void MapDefaultEndpoints_InDevelopment_MapsHealthAliveAndPrometheus()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });
        builder.AddServiceDefaults();

        var app = builder.Build();
        app.MapDefaultEndpoints();

        var routePatterns = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText)
            .ToList();

        routePatterns.Should().Contain("/health");
        routePatterns.Should().Contain("/alive");
        routePatterns.Should().Contain("/metrics");
    }

    [Fact]
    public void InitMigration_InProductionWithoutOptIn_SkipsMigration()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:AutoMigrateOnStartup"] = "false"
        });

        var app = builder.Build();

        // HikkaDbContext is intentionally not registered; InitMigration must return early without resolving it.
        var act = () => app.InitMigration();
        act.Should().NotThrow();
    }
}
