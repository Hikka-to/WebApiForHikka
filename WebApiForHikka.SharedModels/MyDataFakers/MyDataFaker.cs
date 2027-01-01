using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace WebApiForHikka.SharedModels.MyDataFakers;

public static class MyDataFaker
{
    public static string GetFakeUrl =>
        "https://letsenhance.io/static/8f5e523ee6b2479e26ecc91b9c25261e/1015f/MainAfter.jpg";

    public static IFormFile GetFakeImage()
    {
        using var image = new Image<Rgba32>(100, 100);
        using var ms = new MemoryStream();
        image.SaveAsJpeg(ms);
        var byteArray = ms.ToArray();

        var stream = new MemoryStream(byteArray);
        return new FormFile(stream, 0, byteArray.Length, "file", "fake_image.jpg")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
    }
}