using FluentAssertions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WebApiForHikka.WebApi.Extensions;

namespace WebApiForHikka.Test.Extensions;

public class CorsExtensionsTests
{
    [Fact]
    public void AddCorsPolicies_BindsAllowedOriginsArrayFromConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://hikka.io",
                ["Cors:AllowedOrigins:1"] = "https://app.hikka.io"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddCorsPolicies(configuration);

        using var provider = services.BuildServiceProvider();
        var corsOptions = provider.GetRequiredService<IOptions<CorsOptions>>().Value;

        var specificPolicy = corsOptions.GetPolicy(CorsExtensions.AllowSpecificOrigins);
        specificPolicy.Should().NotBeNull();
        specificPolicy!.Origins.Should().BeEquivalentTo(["https://hikka.io", "https://app.hikka.io"]);
        specificPolicy.AllowAnyMethod.Should().BeTrue();
        specificPolicy.AllowAnyHeader.Should().BeTrue();

        var allowAllPolicy = corsOptions.GetPolicy(CorsExtensions.AllowAllOrigins);
        allowAllPolicy.Should().NotBeNull();
        allowAllPolicy!.AllowAnyOrigin.Should().BeTrue();
        allowAllPolicy.AllowAnyMethod.Should().BeTrue();
        allowAllPolicy.AllowAnyHeader.Should().BeTrue();
    }

    [Fact]
    public void AddCorsPolicies_WhenAllowedOriginsMissing_ConfiguresEmptyOrigins()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([])
            .Build();

        var services = new ServiceCollection();
        services.AddCorsPolicies(configuration);

        using var provider = services.BuildServiceProvider();
        var corsOptions = provider.GetRequiredService<IOptions<CorsOptions>>().Value;

        var specificPolicy = corsOptions.GetPolicy(CorsExtensions.AllowSpecificOrigins);
        specificPolicy.Should().NotBeNull();
        specificPolicy!.Origins.Should().BeEmpty();
    }
}
