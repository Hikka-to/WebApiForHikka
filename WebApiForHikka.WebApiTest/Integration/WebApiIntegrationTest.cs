using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.SeoAdditions;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.Dtos.Dto.Users;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Kinds;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.Test.Integration;

public class HikkaWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"HikkaIntegrationTests_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection",
            "Host=localhost;Port=5432;Database=hikka_integration_test;Username=postgres;Password=postgres");
        builder.UseSetting("Jwt:Key", "IntegrationTestSuperSecretSigningKey_AtLeast32BytesLong!");
        builder.UseSetting("Jwt:Issuer", "WebApiForHikka");
        builder.UseSetting("Jwt:Audience", "WebApiForHikka");
        builder.UseSetting("Database:AutoMigrateOnStartup", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HikkaDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<HikkaDbContext>>();
            services.RemoveAll<HikkaDbContext>();
            services.RemoveAll<NpgsqlDataSource>();

            services.AddDbContext<HikkaDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    public async Task EnsureSeededAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<HikkaDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public async Task<string> CreateAdminAndGetTokenAsync(string email, string password)
    {
        await EnsureSeededAsync();

        using (var scope = Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var adminRole = await roleManager.FindByNameAsync(UserStringConstants.AdminRole)
                            ?? throw new InvalidOperationException("Admin role was not seeded.");

            var existing = await userManager.FindByEmailAsync(email);
            if (existing is null)
            {
                var now = DateTime.UtcNow;
                var admin = new User
                {
                    UserName = $"admin_{Guid.NewGuid():N}",
                    Name = "Integration Admin",
                    Email = email,
                    StatusIcon = string.Empty,
                    AllowAdult = true,
                    LastSeenAt = now,
                    UpdatedAt = now,
                    CreatedAt = now,
                    Roles = [adminRole],
                    UserSetting = new UserSetting
                    {
                        IsAutoNext = false,
                        IsAutoPlay = false,
                        IsAutoSkipIntro = false,
                        IsDub = false,
                        IsRomaji = false,
                        IsPrivateAnimeList = false
                    }
                };

                var createResult = await userManager.CreateAsync(admin, password);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException(
                        string.Join("; ", createResult.Errors.Select(e => e.Description)));
            }
        }

        using var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var loginResponse = await client.PostAsJsonAsync("/api/v1/User/LoginAdmin", new UserLoginDto
        {
            Email = email,
            Password = password
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponseUserDto>();
        loginBody.Should().NotBeNull();
        loginBody!.Token.Should().NotBeNullOrWhiteSpace();
        return loginBody.Token;
    }
}

public class WebApiIntegrationTest : IClassFixture<HikkaWebApplicationFactory>
{
    private readonly HikkaWebApplicationFactory _factory;

    public WebApiIntegrationTest(HikkaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateNoRedirectClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task HealthEndpoints_ReturnOkHealthy(string path)
    {
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Be("Healthy");
    }

    [Fact]
    public async Task SwaggerJson_InDevelopment_ReturnsValidOpenApiDocument()
    {
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        var json = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.TryGetProperty("openapi", out var openApiVersion).Should().BeTrue();
        openApiVersion.GetString().Should().StartWith("3.");
        doc.RootElement.TryGetProperty("paths", out var paths).Should().BeTrue();
        paths.EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task AdminEndpoints_WhenUnauthenticated_Return401NotRedirect()
    {
        using var client = CreateNoRedirectClient();

        var createKindResponse = await client.PostAsJsonAsync("/api/v1/Kind", new CreateKindDto
        {
            Slug = "tv-unauth",
            Hint = "TV series",
            SeoAddition = new CreateSeoAdditionDto
            {
                Slug = "tv-unauth-seo",
                Title = "TV",
                Description = "TV description"
            }
        });

        var getUserResponse = await client.GetAsync($"/api/v1/User/{Guid.NewGuid()}");

        createKindResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        getUserResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RegistrationAndLogin_CreatesRegularUser_AndCannotAccessAdminEndpoints()
    {
        await _factory.EnsureSeededAsync();
        using var client = CreateNoRedirectClient();

        var unique = Guid.NewGuid().ToString("N")[..8];
        var email = $"user_{unique}@example.com";
        const string password = "Password123!";

        // 1. Anonymous registration returns JWT for regular User role
        var registerResponse = await client.PostAsJsonAsync("/api/v1/User/Registration", new UserRegistrationDto
        {
            UserName = $"user_{unique}",
            Email = email,
            Password = password
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var registered = await registerResponse.Content.ReadFromJsonAsync<RegistratedResponseUserDto>();
        registered.Should().NotBeNull();
        registered!.JwtToken.Should().NotBeNullOrWhiteSpace();
        registered.Id.Should().NotBeEmpty();

        // 2. Login succeeds with the registered password
        var loginResponse = await client.PostAsJsonAsync("/api/v1/User/Login", new UserLoginDto
        {
            Email = email,
            Password = password
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loggedIn = await loginResponse.Content.ReadFromJsonAsync<LoginResponseUserDto>();
        loggedIn.Should().NotBeNull();
        loggedIn!.Token.Should().NotBeNullOrWhiteSpace();

        // 3. Regular user cannot log in via LoginAdmin
        var loginAdminResponse = await client.PostAsJsonAsync("/api/v1/User/LoginAdmin", new UserLoginDto
        {
            Email = email,
            Password = password
        });
        loginAdminResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 4. Authenticated non-admin request to admin-only endpoint returns 403 Forbidden (NOT 302 redirect)
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loggedIn.Token);
        var forbiddenResponse = await client.GetAsync($"/api/v1/User/{registered.Id}");
        forbiddenResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AnimeGetAll_AnonymousValidRequestReturnsOk_InvalidSearchTermReturns400ProblemJson()
    {
        await _factory.EnsureSeededAsync();
        using var client = CreateNoRedirectClient();

        var validResponse = await client.PostAsJsonAsync("/api/v1/Anime/GetAll", new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 10
        });

        validResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var invalidFilterResponse = await client.PostAsJsonAsync("/api/v1/Anime/GetAll", new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 10,
            Filters =
            [
                [
                    new FilterDto
                    {
                        Column = "Name",
                        SearchTerm = "not-a-valid-guid-or-bad-term",
                        FilterType = FilterType.Like
                    }
                ]
            ]
        });

        // Verify valid string filter succeeds, while invalid Guid/number filter SearchTerm returns 400 ProblemDetails (not 500)
        invalidFilterResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var badFilterResponse = await client.PostAsJsonAsync("/api/v1/Anime/GetAll", new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 10,
            Filters =
            [
                [
                    new FilterDto
                    {
                        Column = "FirstAirDate",
                        SearchTerm = "not-a-date",
                        FilterType = FilterType.Bigger
                    }
                ]
            ]
        });

        badFilterResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        badFilterResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task AdminCrud_OnSeoAdditionEntity_SucceedsWithoutLazyLoadingProxies()
    {
        var token = await _factory.CreateAdminAndGetTokenAsync(
            $"admin_{Guid.NewGuid():N}@example.com",
            "AdminPass123!");

        using var client = CreateNoRedirectClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var slug = $"kind-{Guid.NewGuid():N}"[..16];

        // Create
        var createResponse = await client.PostAsJsonAsync("/api/v1/Kind", new CreateKindDto
        {
            Slug = slug,
            Hint = "Integration test kind",
            SeoAddition = new CreateSeoAdditionDto
            {
                Slug = $"{slug}-seo",
                Title = "Kind SEO Title",
                Description = "Kind SEO Description"
            }
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateResponseDto>();
        created.Should().NotBeNull();
        created!.Id.Should().NotBeEmpty();

        // Get (verifies SeoAddition is eagerly loaded without UseLazyLoadingProxies)
        var getResponse = await client.GetAsync($"/api/v1/Kind/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<GetKindDto>();
        fetched.Should().NotBeNull();
        fetched!.Id.Should().Be(created.Id);
        fetched.Slug.Should().Be(slug);
        fetched.SeoAddition.Should().NotBeNull();
        fetched.SeoAddition.Slug.Should().Be($"{slug}-seo");
        fetched.SeoAddition.Title.Should().Be("Kind SEO Title");

        // GetAll (verifies eager loading on paginated read-only query)
        var getAllResponse = await client.PostAsJsonAsync("/api/v1/Kind/GetAll", new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 50
        });
        getAllResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await getAllResponse.Content.ReadFromJsonAsync<ReturnPageDto<GetKindDto>>();
        page.Should().NotBeNull();
        page!.Models.Should().Contain(k => k.Id == created.Id && k.SeoAddition.Slug == $"{slug}-seo");

        // Delete
        var deleteResponse = await client.DeleteAsync($"/api/v1/Kind/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deleted
        var getAfterDeleteResponse = await client.GetAsync($"/api/v1/Kind/{created.Id}");
        getAfterDeleteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
