using FluentAssertions;
using Microsoft.AspNetCore.Http;
using SkiaSharp;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;

namespace WebApiForHikka.Test.Shared.Helpers;

public sealed class FileHelperTest : IDisposable
{
    private readonly FileHelper _fileHelper = new();
    private readonly string[] _testRelativePath;
    private readonly string _testDirectory;

    public FileHelperTest()
    {
        var uniqueFolder = $"filehelper-test-{Guid.NewGuid():N}";
        _testRelativePath = ["test-artifacts", uniqueFolder];
        _testDirectory = Path.Combine(Directory.GetCurrentDirectory(), "test-artifacts", uniqueFolder);
        Directory.CreateDirectory(_testDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, recursive: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../appsettings.json")]
    [InlineData("..\\appsettings.json")]
    [InlineData("sub/../../appsettings.json")]
    [InlineData("nested/image.webp")]
    [InlineData("nested\\image.webp")]
    [InlineData("/etc/passwd")]
    [InlineData(@"C:\Windows\win.ini")]
    [InlineData(@"\\server\share\secret.txt")]
    public void GetFile_InvalidOrTraversalFileName_ThrowsArgumentException(string invalidFileName)
    {
        var act = () => _fileHelper.GetFile(_testRelativePath, invalidFileName);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GetFile_ValidFileName_ReturnsFileContents()
    {
        var expectedBytes = "safe-image-content"u8.ToArray();
        var fileName = "poster.webp";
        File.WriteAllBytes(Path.Combine(_testDirectory, fileName), expectedBytes);

        var actualBytes = _fileHelper.GetFile(_testRelativePath, fileName);

        actualBytes.Should().Equal(expectedBytes);
    }

    [Fact]
    public void GetFile_MissingValidFileName_ThrowsFileNotFoundException()
    {
        var act = () => _fileHelper.GetFile(_testRelativePath, "nonexistent.webp");

        act.Should().Throw<FileNotFoundException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../appsettings.json")]
    [InlineData("..\\appsettings.json")]
    [InlineData("/etc/passwd")]
    [InlineData(@"C:\Windows\win.ini")]
    public void DeleteFile_InvalidOrTraversalFileName_ThrowsArgumentException(string invalidFileName)
    {
        var act = () => _fileHelper.DeleteFile(_testRelativePath, invalidFileName);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void DeleteFile_ValidFileName_DeletesOnlyTargetFile()
    {
        var targetPath = Path.Combine(_testDirectory, "delete-me.webp");
        var siblingPath = Path.Combine(_testDirectory, "keep-me.webp");
        File.WriteAllBytes(targetPath, [1, 2, 3]);
        File.WriteAllBytes(siblingPath, [4, 5, 6]);

        _fileHelper.DeleteFile(_testRelativePath, "delete-me.webp");

        File.Exists(targetPath).Should().BeFalse();
        File.Exists(siblingPath).Should().BeTrue();
    }

    [Fact]
    public void DeleteFile_MissingDirectory_DoesNotThrow()
    {
        string[] missingPath = ["test-artifacts", $"missing-{Guid.NewGuid():N}"];

        var act = () => _fileHelper.DeleteFile(missingPath, "poster.webp");

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../evil")]
    [InlineData("..\\evil")]
    [InlineData("nested/evil")]
    [InlineData("/etc/evil")]
    [InlineData(@"C:\evil")]
    public void UploadFileImage_InvalidOrTraversalFileName_ThrowsArgumentException(string invalidFileName)
    {
        var formFile = CreateTestPngFormFile();

        var act = () => _fileHelper.UploadFileImage(formFile, _testRelativePath, invalidFileName);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UploadFileImage_ValidFileName_WritesWebpInsideTargetDirectory()
    {
        var formFile = CreateTestPngFormFile();

        var savedPath = _fileHelper.UploadFileImage(formFile, _testRelativePath, "avatar-123");

        Path.GetDirectoryName(savedPath).Should().Be(Path.GetFullPath(_testDirectory));
        Path.GetFileName(savedPath).Should().Be("avatar-123.webp");
        File.Exists(savedPath).Should().BeTrue();
        new FileInfo(savedPath).Length.Should().BeGreaterThan(0);
    }

    private static IFormFile CreateTestPngFormFile()
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        var stream = new MemoryStream(encoded.ToArray());

        return new FormFile(stream, 0, stream.Length, "image", "test.png")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };
    }
}
