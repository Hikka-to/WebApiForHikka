using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithoutSeoAddition.EpisodeImages;
using WebApiForHikka.Application.WithoutSeoAddition.UserSettings;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Application.WithSeoAddition.Characters;
using WebApiForHikka.Application.WithSeoAddition.Countries;
using WebApiForHikka.Application.WithSeoAddition.Dubs;
using WebApiForHikka.Application.WithSeoAddition.Episodes;
using WebApiForHikka.Application.WithSeoAddition.Kinds;
using WebApiForHikka.Application.WithSeoAddition.Periods;
using WebApiForHikka.Application.WithSeoAddition.RestrictedRatings;
using WebApiForHikka.Application.WithSeoAddition.Sources;
using WebApiForHikka.Application.WithSeoAddition.Statuses;
using WebApiForHikka.Application.WithSeoAddition.Tags;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;
using WebApiForHikka.SharedFunction.JwtTokenFactories;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.WebApi.Controllers;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Animes;
using WebApiForHikka.WebApi.Extensions;
using WebApiForHikka.WebApi.Helpers;

namespace WebApiForHikka.Test.Controllers;

public class ControllerDiActivationTest
{
    public static IEnumerable<object[]> InvalidFileExceptions()
    {
        yield return [new ArgumentException("Invalid file name.")];
        yield return [new UnauthorizedAccessException("Access denied.")];
    }

    public static IEnumerable<object[]> MissingFileExceptions()
    {
        yield return [new FileNotFoundException("Not found.")];
        yield return [new DirectoryNotFoundException("Directory not found.")];
    }

    [Fact]
    public void AllNonAbstractControllers_CanBeActivatedFromProductionDiRegistrations()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AppSettingsStringConstants.JwtKey] = "TestSecretKeyForControllerDiActivation123456!",
                [AppSettingsStringConstants.JwtIssuer] = "hikka-test-issuer",
                [AppSettingsStringConstants.JwtAudience] = "hikka-test-audience"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddControllers();
        services.AddAutoMapper(typeof(MappingProfiles).Assembly);
        services.AddDbContext<HikkaDbContext>(options =>
            options.UseInMemoryDatabase($"ControllerDiActivation_{Guid.NewGuid()}"));
        services.AddApplication(configuration);
        services.AddHttpContextAccessor();
        services.AddIdentity();
        services.AddJwtAuthentication(configuration);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true
        });

        var controllerTypes = typeof(UserController).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();

        controllerTypes.Should().NotBeEmpty();
        controllerTypes.Should().Contain(typeof(ProviderController));
        controllerTypes.Should().Contain(typeof(ResourceController));
        controllerTypes.Should().Contain(typeof(ReviewController));
        controllerTypes.Should().Contain(typeof(ReviewLikeController));
        controllerTypes.Should().Contain(typeof(UserAnimeListTypeController));
        controllerTypes.Should().Contain(typeof(UserRecommendationController));

        using var scope = provider.CreateScope();
        foreach (var controllerType in controllerTypes)
        {
            var instance = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType);
            instance.Should().NotBeNull($"controller {controllerType.FullName} must resolve all dependencies from DI");
        }
    }

    [Fact]
    public async Task CrudControllerForModelWithSeoAddition_Delete_CapturesSeoAdditionIdBeforeModelDelete()
    {
        var seoAdditionId = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        var callOrder = new List<string>();

        var model = new Kind
        {
            Id = modelId,
            Slug = "tv",
            Hint = "TV Series",
            SeoAddition = new SeoAddition
            {
                Id = seoAdditionId,
                Slug = "tv-seo",
                Title = "TV",
                Description = "TV description"
            }
        };

        var kindService = new Mock<IKindService>();
        kindService.Setup(s => s.GetAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        kindService.Setup(s => s.DeleteAsync(modelId, It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                callOrder.Add("CrudDelete");
                // Simulate detached EF proxy losing navigation property after delete
                model.SeoAddition = null!;
            })
            .Returns(Task.CompletedTask);

        var seoAdditionService = new Mock<ISeoAdditionService>();
        seoAdditionService.Setup(s => s.DeleteAsync(seoAdditionId, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("SeoDelete"))
            .Returns(Task.CompletedTask);

        var controller = new KindController(
            kindService.Object,
            seoAdditionService.Object,
            Mock.Of<IMapper>(),
            Mock.Of<IHttpContextAccessor>());

        var result = await controller.Delete(modelId, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        callOrder.Should().Equal("CrudDelete", "SeoDelete");
        seoAdditionService.Verify(s => s.DeleteAsync(seoAdditionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnimeController_Delete_CapturesSeoAdditionIdBeforeModelDelete()
    {
        var seoAdditionId = Guid.NewGuid();
        var animeId = Guid.NewGuid();
        var callOrder = new List<string>();

        var anime = GetAnimeModels.GetSample();
        anime.Id = animeId;
        anime.SeoAddition.Id = seoAdditionId;

        var animeService = new Mock<IAnimeService>();
        animeService.Setup(s => s.GetAsync(animeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anime);
        animeService.Setup(s => s.DeleteAsync(animeId, It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                callOrder.Add("AnimeDelete");
                anime.SeoAddition = null!;
            })
            .Returns(Task.CompletedTask);

        var seoAdditionService = new Mock<ISeoAdditionService>();
        seoAdditionService.Setup(s => s.DeleteAsync(seoAdditionId, It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("SeoDelete"))
            .Returns(Task.CompletedTask);

        var controller = new AnimeController(
            animeService.Object,
            seoAdditionService.Object,
            Mock.Of<IMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IKindService>(),
            Mock.Of<IStatusService>(),
            Mock.Of<IPeriodService>(),
            Mock.Of<IRestrictedRatingService>(),
            Mock.Of<ISourceService>(),
            Mock.Of<ITagService>(),
            Mock.Of<ICountryService>(),
            Mock.Of<ICharacterService>(),
            Mock.Of<IDubService>(),
            Mock.Of<IAnimeBackdropService>(),
            Mock.Of<IFileHelper>(),
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = await controller.Delete(animeId, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        callOrder.Should().Equal("AnimeDelete", "SeoDelete");
        seoAdditionService.Verify(s => s.DeleteAsync(seoAdditionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EpisodeImageController_Delete_DoesNotDuplicateFileDeletion()
    {
        var imageId = Guid.NewGuid();
        var episodeImage = new EpisodeImage
        {
            Id = imageId,
            Path = "episode-image.webp",
            Width = 1920,
            Height = 1080,
            Colors = [12345],
            Episode = null!
        };

        var episodeImageService = new Mock<IEpisodeImageService>();
        episodeImageService.Setup(s => s.GetAsync(imageId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(episodeImage);
        episodeImageService.Setup(s => s.DeleteAsync(imageId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var fileHelper = new Mock<IFileHelper>();

        var controller = new EpisodeImageController(
            episodeImageService.Object,
            Mock.Of<IMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IEpisodeService>(),
            fileHelper.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = await controller.Delete(imageId, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        episodeImageService.Verify(s => s.DeleteAsync(imageId, It.IsAny<CancellationToken>()), Times.Once);
        fileHelper.Verify(f => f.DeleteFile(It.IsAny<string>()), Times.Never);
        fileHelper.Verify(f => f.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [MemberData(nameof(InvalidFileExceptions))]
    public void UserController_GetAvatarAndBackdrop_InvalidFile_ReturnsBadRequest(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = CreateUserController(fileHelper.Object);

        controller.GetAvatarImage("../appsettings.json").Should().BeOfType<BadRequestObjectResult>();
        controller.GetBackdropImage("../appsettings.json").Should().BeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(MissingFileExceptions))]
    public void UserController_GetAvatarAndBackdrop_MissingFile_ReturnsNotFound(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = CreateUserController(fileHelper.Object);

        controller.GetAvatarImage("missing.webp").Should().BeOfType<NotFoundResult>();
        controller.GetBackdropImage("missing.webp").Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UserController_GetAll_InvalidSortColumn_ReturnsBadRequest()
    {
        var services = new ServiceCollection();
        services.AddDbContext<HikkaDbContext>(options =>
            options.UseInMemoryDatabase($"UserControllerSortValidation_{Guid.NewGuid()}"));
        using var provider = services.BuildServiceProvider();

        var controller = CreateUserController(Mock.Of<IFileHelper>(), provider);
        var dto = new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 10,
            Sorts = [new SortDto { Column = "NonExistentColumn", SortOrder = SortOrder.Asc }]
        };

        var result = await controller.GetAll(dto, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UserController_GetAll_InvalidFilterColumn_ReturnsBadRequest()
    {
        var services = new ServiceCollection();
        services.AddDbContext<HikkaDbContext>(options =>
            options.UseInMemoryDatabase($"UserControllerFilterValidation_{Guid.NewGuid()}"));
        using var provider = services.BuildServiceProvider();

        var controller = CreateUserController(Mock.Of<IFileHelper>(), provider);
        var dto = new FilterPaginationDto
        {
            PageNumber = 1,
            PageSize = 10,
            Filters =
            [
                [new FilterDto { Column = "NonExistentColumn", SearchTerm = "abc", FilterType = FilterType.Like }]
            ]
        };

        var result = await controller.GetAll(dto, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    private static UserController CreateUserController(IFileHelper fileHelper, IServiceProvider? requestServices = null)
    {
        var roleStore = Mock.Of<IRoleStore<IdentityRole<Guid>>>();
        var roleManager = new RoleManager<IdentityRole<Guid>>(
            roleStore,
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<RoleManager<IdentityRole<Guid>>>>());

        var httpContext = new DefaultHttpContext();
        if (requestServices is not null)
            httpContext.RequestServices = requestServices;

        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        return new UserController(
            Mock.Of<IUserService>(),
            Mock.Of<IJwtTokenFactory>(),
            new ConfigurationBuilder().Build(),
            roleManager,
            Mock.Of<IMapper>(),
            httpContextAccessor,
            Mock.Of<IUserSettingService>(),
            fileHelper,
            Mock.Of<ILinkFactory>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }
}
