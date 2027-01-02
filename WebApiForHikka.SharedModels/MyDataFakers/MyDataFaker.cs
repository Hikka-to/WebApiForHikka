using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace WebApiForHikka.SharedModels.MyDataFakers;

public static class MyDataFaker
{
    public static string GetFakeUrl =>
        "https://letsenhance.io/static/8f5e523ee6b2479e26ecc91b9c25261e/1015f/MainAfter.jpg";

    public static IFormFile GetFakeImage()
    {
        using var bitmap = new SKBitmap(100, 100);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        var byteArray = data.ToArray();

        var stream = new MemoryStream(byteArray);
        return new FormFile(stream, 0, byteArray.Length, "file", "fake_image.jpg")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
    }
}