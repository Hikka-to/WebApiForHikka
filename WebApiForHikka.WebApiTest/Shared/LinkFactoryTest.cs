using FluentAssertions;
using Microsoft.AspNetCore.Http;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;

namespace WebApiForHikka.Test.Shared;

public class LinkFactoryTest
{
    private readonly LinkFactory _linkFactory = new();

    private static HttpRequest CreateRequest(string scheme, string host, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        context.Request.Path = new PathString(path);
        return context.Request;
    }

    [Fact]
    public void GetLinkForDownloadImage_GetByIdPath_BuildsDownloadUrlWithoutThrowing()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest("https", "api.hikka.to", $"/api/v1/Anime/{id}");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadImage", "Get", "/var/data/posters/naruto.jpg");

        result.Should().Be("https://api.hikka.to/api/v1/Anime/downloadImage/naruto.jpg");
    }

    [Fact]
    public void GetLinkForDownloadImage_LowercaseGetAllPath_BuildsDownloadUrlCaseInsensitively()
    {
        var request = CreateRequest("http", "localhost:5192", "/api/v1/anime/getall");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadImage", "GetAll", "posters/bleach.png");

        result.Should().Be("http://localhost:5192/api/v1/anime/downloadImage/bleach.png");
    }

    [Fact]
    public void GetLinkForDownloadImage_WindowsPath_ExtractsFileNameOnly()
    {
        var request = CreateRequest("https", "localhost:7076", "/api/v1/Character/GetAll");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadImage", "GetAll", @"C:\inetpub\uploads\characters\luffy.webp");

        result.Should().Be("https://localhost:7076/api/v1/Character/downloadImage/luffy.webp");
    }

    [Fact]
    public void GetLinkForDownloadImage_LinuxPath_ExtractsFileNameOnlyWithoutLeakingDirectories()
    {
        var request = CreateRequest("https", "localhost:7076", "/api/v1/EpisodeImage/GetAll/");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadFile", "GetAll", "/srv/hikka/storage/episode-images/ep1.png");

        result.Should().Be("https://localhost:7076/api/v1/EpisodeImage/downloadFile/ep1.png");
    }

    [Fact]
    public void GetLinkForDownloadImage_ControllerNameContainsEndpointSubstring_StripsOnlyIdSegment()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest("https", "api.hikka.to", $"/api/v1/Target/{id}");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadImage", "Get", "/images/test.jpg");

        result.Should().Be("https://api.hikka.to/api/v1/Target/downloadImage/test.jpg");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetLinkForDownloadImage_NullOrEmptyImagePath_ReturnsEmptyString(string? imagePath)
    {
        var request = CreateRequest("https", "api.hikka.to", "/api/v1/Anime/GetAll");

        var result = _linkFactory.GetLinkForDownloadImage(
            request, "downloadImage", "GetAll", imagePath!);

        result.Should().BeEmpty();
    }
}
