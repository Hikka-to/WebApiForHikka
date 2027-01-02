using WebApiForHikka.WebApi.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithoutSeoAddition.EpisodeImages;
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
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Animes;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Characters;

namespace WebApiForHikka.Test.Controllers;

public class ImageDownloadControllerErrorHandlingTest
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

    [Theory]
    [MemberData(nameof(InvalidFileExceptions))]
    public void AnimeBackdropController_GetImage_InvalidFile_ReturnsBadRequest(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetSafeFilePath(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new AnimeBackdropController(
            Mock.Of<IAnimeBackdropService>(),
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IAnimeService>(),
            fileHelper.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = controller.GetImage("../appsettings.json");

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(MissingFileExceptions))]
    public void AnimeBackdropController_GetImage_MissingFile_ReturnsNotFound(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetSafeFilePath(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new AnimeBackdropController(
            Mock.Of<IAnimeBackdropService>(),
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IAnimeService>(),
            fileHelper.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = controller.GetImage("missing.webp");

        result.Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [MemberData(nameof(InvalidFileExceptions))]
    public void EpisodeImageController_GetImage_InvalidFile_ReturnsBadRequest(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new EpisodeImageController(
            null!,
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IEpisodeService>(),
            fileHelper.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = controller.GetImage("../appsettings.json");

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(MissingFileExceptions))]
    public void EpisodeImageController_GetImage_MissingFile_ReturnsNotFound(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new EpisodeImageController(
            null!,
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IEpisodeService>(),
            fileHelper.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = controller.GetImage("missing.webp");

        result.Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [MemberData(nameof(InvalidFileExceptions))]
    public void AnimeController_GetImageAndGetBackdrop_InvalidFile_ReturnsBadRequest(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = CreateAnimeController(fileHelper.Object);

        controller.GetImage("../appsettings.json").Should().BeOfType<BadRequestObjectResult>();
        controller.GetBackdrop("../appsettings.json").Should().BeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(MissingFileExceptions))]
    public void AnimeController_GetImageAndGetBackdrop_MissingFile_ReturnsNotFound(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = CreateAnimeController(fileHelper.Object);

        controller.GetImage("missing.webp").Should().BeOfType<NotFoundResult>();
        controller.GetBackdrop("missing.webp").Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [MemberData(nameof(InvalidFileExceptions))]
    public void CharacterController_GetImage_InvalidFile_ReturnsBadRequest(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new CharacterController(
            Mock.Of<ICharacterService>(),
            Mock.Of<ISeoAdditionService>(),
            Mock.Of<ITagService>(),
            Mock.Of<IAnimeService>(),
            fileHelper.Object,
            Mock.Of<ILinkFactory>(),
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>());

        var result = controller.GetImage("../appsettings.json");

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Theory]
    [MemberData(nameof(MissingFileExceptions))]
    public void CharacterController_GetImage_MissingFile_ReturnsNotFound(Exception exception)
    {
        var fileHelper = new Mock<IFileHelper>();
        fileHelper.Setup(f => f.GetFile(It.IsAny<string[]>(), It.IsAny<string>())).Throws(exception);

        var controller = new CharacterController(
            Mock.Of<ICharacterService>(),
            Mock.Of<ISeoAdditionService>(),
            Mock.Of<ITagService>(),
            Mock.Of<IAnimeService>(),
            fileHelper.Object,
            Mock.Of<ILinkFactory>(),
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>());

        var result = controller.GetImage("missing.webp");

        result.Should().BeOfType<NotFoundResult>();
    }

    private static AnimeController CreateAnimeController(IFileHelper fileHelper) =>
        new(
            Mock.Of<IAnimeService>(),
            Mock.Of<ISeoAdditionService>(),
            Mock.Of<IHikkaMapper>(),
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
            fileHelper,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());
}
