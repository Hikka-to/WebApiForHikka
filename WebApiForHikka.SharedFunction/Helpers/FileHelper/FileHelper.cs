using Microsoft.AspNetCore.Http;
using SkiaSharp;
// using Image = SixLabors.ImageSharp.Image;

namespace WebApiForHikka.SharedFunction.Helpers.FileHelper;

public class FileHelper : IFileHelper
{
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
        using var inputStream = file.OpenReadStream();
        using var skBitmap = SKBitmap.Decode(inputStream);
        using var image = SKImage.FromBitmap(skBitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, 80);
        using var stream = File.OpenWrite(path);
        data.SaveTo(stream);
    }

    public string UploadFileImage(IFormFile file, string[] path)
    {
        var targetDirectory = ResolveTargetDirectory(path);
        Directory.CreateDirectory(targetDirectory);

        var fileNameWithoutExtension = Guid.NewGuid();
        var webPFileName = $"{fileNameWithoutExtension}.webp";
        var filePath = Path.Combine(targetDirectory, webPFileName);

        using var inputStream = file.OpenReadStream();
        using var skBitmap = SKBitmap.Decode(inputStream);
        using var image = SKImage.FromBitmap(skBitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, 100);
        using var stream = File.OpenWrite(filePath);
        data.SaveTo(stream);

        return filePath;
    }


    public string UploadFileImage(IFormFile file, string[] path, string fileName)
    {
        ValidateFileName(fileName);

        var targetDirectory = ResolveTargetDirectory(path);
        var filePath = ResolveSafeFilePath(path, $"{fileName}.webp");
        Directory.CreateDirectory(targetDirectory);

        using var inputStream = file.OpenReadStream();
        using var skBitmap = SKBitmap.Decode(inputStream);
        using var image = SKImage.FromBitmap(skBitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, 80);
        using var stream = File.OpenWrite(filePath);
        data.SaveTo(stream);

        return filePath;
    }

    public (int height, int width) GetHeightAndWidthOfImage(IFormFile file)
    {
        using var inputStream = file.OpenReadStream();
        using var skBitmap = SKBitmap.Decode(inputStream);
        return (skBitmap.Height, skBitmap.Width);
    }
}