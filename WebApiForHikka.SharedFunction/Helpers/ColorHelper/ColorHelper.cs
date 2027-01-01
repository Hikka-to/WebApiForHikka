using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace WebApiForHikka.SharedFunction.Helpers.ColorHelper;

public class ColorHelper : IColorHelper
{
    public const int MaxImageDimension = 8192;

    public List<int> GetListOfColorsFromImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file was provided.", nameof(file));

        using var inputStream = file.OpenReadStream();
        using var codec = SKCodec.Create(inputStream)
            ?? throw new ArgumentException("Invalid or unsupported image file.", nameof(file));

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || info.Width > MaxImageDimension || info.Height > MaxImageDimension)
            throw new ArgumentException(
                $"Image dimensions ({info.Width}x{info.Height}) are out of the allowed range (1..{MaxImageDimension}).",
                nameof(file));

        using var bitmap = SKBitmap.Decode(codec)
            ?? throw new ArgumentException("Failed to decode image.", nameof(file));

        var width = bitmap.Width;
        var height = bitmap.Height;

        var middleLeft = bitmap.GetPixel(0, height / 2);
        var middleRight = bitmap.GetPixel(width - 1, height / 2);
        var topMiddle = bitmap.GetPixel(width / 2, 0);
        var bottomMiddle = bitmap.GetPixel(width / 2, height - 1);

        return
        [
            PackRgb(middleLeft),
            PackRgb(middleRight),
            PackRgb(topMiddle),
            PackRgb(bottomMiddle)
        ];
    }

    private static int PackRgb(SKColor color)
    {
        return (color.Red << 16) | (color.Green << 8) | color.Blue;
    }
}