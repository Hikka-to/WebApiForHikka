using Microsoft.AspNetCore.Http;
using SkiaSharp;
// using Image = SixLabors.ImageSharp.Image;

namespace WebApiForHikka.SharedFunction.Helpers.FileHelper;

public class FileHelper : IFileHelper
{
    public const int MaxImageDimension = 8192;
    private const int WebpQuality = 80;

    private static void ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName is "." or ".." ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..") ||
            Path.IsPathRooted(fileName) ||
            Path.GetFileName(fileName) != fileName)
        {
            throw new ArgumentException("Invalid file name.", nameof(fileName));
        }
    }

    private static string ResolveTargetDirectory(string[] path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Path.GetFullPath(Path.Combine([Directory.GetCurrentDirectory(), .. path]));
    }

    private static string ResolveSafeFilePath(string[] path, string fileName)
    {
        ValidateFileName(fileName);

        var fullRoot = ResolveTargetDirectory(path);
        var fullRootWithSeparator = fullRoot.EndsWith(Path.DirectorySeparatorChar)
            ? fullRoot
            : fullRoot + Path.DirectorySeparatorChar;

        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, fileName));

        if (!fullPath.StartsWith(fullRootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Access to the requested path is denied.");
        }

        return fullPath;
    }

    public void DeleteFile(string[] path, string fileName)
    {
        var filePath = ResolveSafeFilePath(path, fileName);

        try
        {
            File.Delete(filePath);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    public void DeleteFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            File.Delete(path);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    public byte[] GetFile(string path)
    {
        return File.ReadAllBytes(path);
    }

    public byte[] GetFile(string[] path, string fileName)
    {
        var filePath = ResolveSafeFilePath(path, fileName);

        return File.ReadAllBytes(filePath);
    }

    public void OverrideFileImage(IFormFile file, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Invalid file path.", nameof(path));

        using var encodedData = EncodeImageToWebp(file);
        WriteEncodedDataAtomically(encodedData, path);
    }

    public string UploadFileImage(IFormFile file, string[] path)
    {
        var targetDirectory = ResolveTargetDirectory(path);
        Directory.CreateDirectory(targetDirectory);

        var fileNameWithoutExtension = Guid.NewGuid();
        var webPFileName = $"{fileNameWithoutExtension}.webp";
        var filePath = Path.Combine(targetDirectory, webPFileName);

        using var encodedData = EncodeImageToWebp(file);
        WriteEncodedDataAtomically(encodedData, filePath);

        return filePath;
    }

    public string UploadFileImage(IFormFile file, string[] path, string fileName)
    {
        ValidateFileName(fileName);

        var targetDirectory = ResolveTargetDirectory(path);
        var filePath = ResolveSafeFilePath(path, $"{fileName}.webp");
        Directory.CreateDirectory(targetDirectory);

        using var encodedData = EncodeImageToWebp(file);
        WriteEncodedDataAtomically(encodedData, filePath);

        return filePath;
    }

    public (int height, int width) GetHeightAndWidthOfImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file was provided.", nameof(file));

        using var inputStream = file.OpenReadStream();
        using var codec = CreateValidatedCodec(inputStream);
        return (codec.Info.Height, codec.Info.Width);
    }

    private static SKCodec CreateValidatedCodec(Stream inputStream)
    {
        var codec = SKCodec.Create(inputStream)
            ?? throw new ArgumentException("Invalid or unsupported image file.");

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || info.Width > MaxImageDimension || info.Height > MaxImageDimension)
        {
            codec.Dispose();
            throw new ArgumentException(
                $"Image dimensions ({info.Width}x{info.Height}) are out of the allowed range (1..{MaxImageDimension}).");
        }

        return codec;
    }

    private static SKData EncodeImageToWebp(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file was provided.", nameof(file));

        using var inputStream = file.OpenReadStream();
        using var codec = CreateValidatedCodec(inputStream);
        using var skBitmap = SKBitmap.Decode(codec)
            ?? throw new ArgumentException("Failed to decode image.", nameof(file));
        using var image = SKImage.FromBitmap(skBitmap)
            ?? throw new InvalidOperationException("Failed to create image from decoded bitmap.");

        return image.Encode(SKEncodedImageFormat.Webp, WebpQuality)
            ?? throw new InvalidOperationException("Failed to encode image to WebP format.");
    }

    private static void WriteEncodedDataAtomically(SKData encodedData, string targetPath)
    {
        var directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var tempDirectory = string.IsNullOrEmpty(directory) ? Directory.GetCurrentDirectory() : directory;
        var tempPath = Path.Combine(tempDirectory, $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = File.Create(tempPath))
            {
                encodedData.SaveTo(stream);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Best-effort cleanup of temporary file
                }
            }

            throw;
        }
    }
}