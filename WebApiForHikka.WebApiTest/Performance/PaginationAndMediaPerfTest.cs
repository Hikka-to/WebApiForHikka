using WebApiForHikka.WebApi.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SkiaSharp;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Constants.Controllers;
using WebApiForHikka.Domain;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Shared;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

namespace WebApiForHikka.Test.Performance;

public sealed class PaginationAndMediaPerfTest : SharedTest, IDisposable
{
    private readonly FileHelper _fileHelper = new();
    private readonly ColorHelper _colorHelper = new();
    private readonly string[] _testRelativePath;
    private readonly string _testDirectory;

    public PaginationAndMediaPerfTest()
    {
        var uniqueFolder = $"perf-media-test-{Guid.NewGuid():N}";
        _testRelativePath = ["test-artifacts", uniqueFolder];
        _testDirectory = Path.Combine(Directory.GetCurrentDirectory(), "test-artifacts", uniqueFolder);
        Directory.CreateDirectory(_testDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, recursive: true);
    }

    [Fact]
    public async Task TagRepository_GetAllGenresAsync_ClampsNonPositivePageNumberAndPageSize()
    {
        var dbContext = GetDatabaseContext();
        var repository = new TagRepository(dbContext);

        for (var i = 0; i < 3; i++)
        {
            var tag = GetTagModels.GetSample();
            tag.IsGenre = true;
            tag.IsCharacterTag = false;
            await repository.AddAsync(tag, CancellationToken);
        }

        var result = await repository.GetAllGenresAsync(
            new FilterPagination { PageNumber = 0, PageSize = 0 },
            CancellationToken);

        result.Total.Should().Be(3);
        result.Models.Should().HaveCount(1);
    }

    [Fact]
    public async Task TagRepository_GetAllTagForCharactersAsync_OverflowPageNumber_ReturnsEmptyWithoutOverflow()
    {
        var dbContext = GetDatabaseContext();
        var repository = new TagRepository(dbContext);

        for (var i = 0; i < 2; i++)
        {
            var tag = GetTagModels.GetSample();
            tag.IsGenre = false;
            tag.IsCharacterTag = true;
            await repository.AddAsync(tag, CancellationToken);
        }

        var result = await repository.GetAllTagForCharactersAsync(
            new FilterPagination { PageNumber = int.MaxValue, PageSize = 100 },
            CancellationToken);

        result.Total.Should().Be(2);
        result.Models.Should().BeEmpty();
    }

    [Fact]
    public async Task TagRepository_GetAllGenresAsync_NoSorts_OrdersDeterministicallyByIdAcrossPages()
    {
        var dbContext = GetDatabaseContext();
        var repository = new TagRepository(dbContext);

        var insertedIds = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var tag = GetTagModels.GetSample();
            tag.IsGenre = true;
            tag.IsCharacterTag = false;
            insertedIds.Add(await repository.AddAsync(tag, CancellationToken));
        }

        var expectedOrder = insertedIds.OrderBy(id => id).ToList();

        var page1 = await repository.GetAllGenresAsync(
            new FilterPagination { PageNumber = 1, PageSize = 2 },
            CancellationToken);
        var page2 = await repository.GetAllGenresAsync(
            new FilterPagination { PageNumber = 2, PageSize = 2 },
            CancellationToken);
        var page3 = await repository.GetAllGenresAsync(
            new FilterPagination { PageNumber = 3, PageSize = 2 },
            CancellationToken);

        page1.Total.Should().Be(5);
        page2.Total.Should().Be(5);
        page3.Total.Should().Be(5);

        var combinedIds = page1.Models
            .Concat(page2.Models)
            .Concat(page3.Models)
            .Select(t => t.Id)
            .ToList();

        combinedIds.Should().Equal(expectedOrder);
    }

    [Fact]
    public void FileHelper_GetSafeFilePath_ValidExistingFile_ReturnsNormalizedPath()
    {
        var fileName = "backdrop.webp";
        var expectedPath = Path.GetFullPath(Path.Combine(_testDirectory, fileName));
        File.WriteAllBytes(expectedPath, [1, 2, 3, 4]);

        var resolvedPath = _fileHelper.GetSafeFilePath(_testRelativePath, fileName);

        resolvedPath.Should().Be(expectedPath);
    }

    [Fact]
    public void FileHelper_GetSafeFilePath_MissingFile_ThrowsFileNotFoundException()
    {
        var act = () => _fileHelper.GetSafeFilePath(_testRelativePath, "missing.webp");

        act.Should().Throw<FileNotFoundException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../appsettings.json")]
    [InlineData("..\\appsettings.json")]
    [InlineData("nested/image.webp")]
    [InlineData("/etc/passwd")]
    public void FileHelper_GetSafeFilePath_TraversalOrInvalidFileName_ThrowsArgumentException(string invalidFileName)
    {
        var act = () => _fileHelper.GetSafeFilePath(_testRelativePath, invalidFileName);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void FileHelper_UploadImageWithMetadata_SingleDecodeMatchesDimensionsColorsAndWritesWebp()
    {
        var pngBytes = CreateMultiColorTestPngBytes(width: 10, height: 6);
        var uploadFile = CreateFormFile(pngBytes, "backdrop.png");
        var colorCheckFile = CreateFormFile(pngBytes, "backdrop.png");
        var expectedColors = _colorHelper.GetListOfColorsFromImage(colorCheckFile);

        var (filePath, height, width, colors) = _fileHelper.UploadImageWithMetadata(uploadFile, _testRelativePath);

        height.Should().Be(6);
        width.Should().Be(10);
        colors.Should().Equal(expectedColors);
        Path.GetDirectoryName(filePath).Should().Be(Path.GetFullPath(_testDirectory));
        Path.GetExtension(filePath).Should().Be(".webp");
        File.Exists(filePath).Should().BeTrue();

        var savedBytes = File.ReadAllBytes(filePath);
        using var decoded = SKBitmap.Decode(savedBytes);
        decoded.Should().NotBeNull();
        decoded!.Width.Should().Be(10);
        decoded.Height.Should().Be(6);
    }

    [Fact]
    public void FileHelper_OverrideImageWithMetadata_OverwritesAtomicallyAndReturnsUpdatedMetadata()
    {
        var targetPath = Path.Combine(_testDirectory, "existing.webp");
        File.WriteAllBytes(targetPath, new byte[4096]);

        var pngBytes = CreateMultiColorTestPngBytes(width: 8, height: 4);
        var overrideFile = CreateFormFile(pngBytes, "new-backdrop.png");
        var expectedColors = _colorHelper.GetListOfColorsFromImage(CreateFormFile(pngBytes, "new-backdrop.png"));

        var (filePath, height, width, colors) = _fileHelper.OverrideImageWithMetadata(overrideFile, targetPath);

        filePath.Should().Be(targetPath);
        height.Should().Be(4);
        width.Should().Be(8);
        colors.Should().Equal(expectedColors);

        using var decoded = SKBitmap.Decode(File.ReadAllBytes(targetPath));
        decoded.Should().NotBeNull();
        decoded!.Width.Should().Be(8);
        decoded.Height.Should().Be(4);
    }

    [Fact]
    public void AnimeBackdropController_GetImage_ValidFile_ReturnsPhysicalFileWithRangeProcessing()
    {
        var expectedPath = Path.Combine(_testDirectory, "streamed.webp");
        File.WriteAllBytes(expectedPath, [1, 2, 3]);

        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock
            .Setup(f => f.GetSafeFilePath(ControllerStringConstants.AnimeBackdropPath, "streamed.webp"))
            .Returns(expectedPath);

        var controller = new AnimeBackdropController(
            Mock.Of<IAnimeBackdropService>(),
            Mock.Of<IHikkaMapper>(),
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IAnimeService>(),
            fileHelperMock.Object,
            Mock.Of<IColorHelper>(),
            Mock.Of<ILinkFactory>());

        var result = controller.GetImage("streamed.webp");

        var physicalFileResult = result.Should().BeOfType<PhysicalFileResult>().Subject;
        physicalFileResult.FileName.Should().Be(expectedPath);
        physicalFileResult.ContentType.Should().Be(ControllerStringConstants.JsonImageReturnType);
        physicalFileResult.FileDownloadName.Should().Be("streamed.webp");
        physicalFileResult.EnableRangeProcessing.Should().BeTrue();
    }

    private static byte[] CreateMultiColorTestPngBytes(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Black);
        bitmap.SetPixel(0, height / 2, new SKColor(0x11, 0x22, 0x33));
        bitmap.SetPixel(width - 1, height / 2, new SKColor(0x44, 0x55, 0x66));
        bitmap.SetPixel(width / 2, 0, new SKColor(0x77, 0x88, 0x99));
        bitmap.SetPixel(width / 2, height - 1, new SKColor(0xAA, 0xBB, 0xCC));

        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static IFormFile CreateFormFile(byte[] bytes, string fileName)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, stream.Length, "image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };
    }
}
