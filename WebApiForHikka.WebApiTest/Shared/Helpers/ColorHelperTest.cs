using FluentAssertions;
using Microsoft.AspNetCore.Http;
using SkiaSharp;
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;

namespace WebApiForHikka.Test.Shared.Helpers;

public sealed class ColorHelperTest
{
    private readonly ColorHelper _colorHelper = new();

    [Fact]
    public void GetListOfColorsFromImage_ValidPng_ReturnsPackedRgbForEdgeMidpoints()
    {
        var leftColor = new SKColor(0x12, 0x34, 0x56);
        var rightColor = new SKColor(0xAB, 0xCD, 0xEF);
        var topColor = new SKColor(0xFF, 0x00, 0x80);
        var bottomColor = new SKColor(0x00, 0xFE, 0x10);

        using var bitmap = new SKBitmap(5, 5);
        bitmap.Erase(SKColors.Black);
        bitmap.SetPixel(0, 2, leftColor);     // middleLeft: (0, height / 2)
        bitmap.SetPixel(4, 2, rightColor);    // middleRight: (width - 1, height / 2)
        bitmap.SetPixel(2, 0, topColor);      // topMiddle: (width / 2, 0)
        bitmap.SetPixel(2, 4, bottomColor);   // bottomMiddle: (width / 2, height - 1)

        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        var stream = new MemoryStream(encoded.ToArray());
        var formFile = new FormFile(stream, 0, stream.Length, "image", "edges.png");

        var colors = _colorHelper.GetListOfColorsFromImage(formFile);

        colors.Should().Equal(
            (0x12 << 16) | (0x34 << 8) | 0x56,
            (0xAB << 16) | (0xCD << 8) | 0xEF,
            (0xFF << 16) | (0x00 << 8) | 0x80,
            (0x00 << 16) | (0xFE << 8) | 0x10
        );
    }

    [Fact]
    public void GetListOfColorsFromImage_NullFile_ThrowsArgumentException()
    {
        var act = () => _colorHelper.GetListOfColorsFromImage(null!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GetListOfColorsFromImage_EmptyStream_ThrowsArgumentException()
    {
        var formFile = new FormFile(Stream.Null, 0, 0, "image", "empty.png");

        var act = () => _colorHelper.GetListOfColorsFromImage(formFile);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GetListOfColorsFromImage_InvalidNonImageBytes_ThrowsArgumentException()
    {
        var bytes = "not-a-valid-image-payload"u8.ToArray();
        var formFile = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "image", "fake.png");

        var act = () => _colorHelper.GetListOfColorsFromImage(formFile);

        act.Should().Throw<ArgumentException>();
    }
}
