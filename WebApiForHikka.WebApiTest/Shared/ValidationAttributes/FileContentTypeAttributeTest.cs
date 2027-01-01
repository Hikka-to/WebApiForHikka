using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using WebApiForHikka.Dtos.MyOwnValidationAttribute.FileValidationAttributes;

namespace WebApiForHikka.Test.Shared.ValidationAttributes;

public class FileContentTypeAttributeTest
{
    private static IFormFile CreateFileWithContentType(string? contentType)
    {
        var mock = new Mock<IFormFile>();
        mock.SetupGet(f => f.ContentType).Returns(contentType!);
        return mock.Object;
    }

    [Fact]
    public void IsValid_NullValue_ReturnsTrue()
    {
        var attribute = new FileContentTypeAttribute("image/*");

        attribute.IsValid(null).Should().BeTrue();
    }

    [Fact]
    public void IsValid_NonFormFileValue_ThrowsArgumentException()
    {
        var attribute = new FileContentTypeAttribute("image/*");

        var act = () => attribute.IsValid("not-a-file");

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsValid_NullOrEmptyContentType_ReturnsFalse(string? contentType)
    {
        var attribute = new FileContentTypeAttribute("*");
        var file = CreateFileWithContentType(contentType);

        attribute.IsValid(file).Should().BeFalse();
    }

    [Theory]
    [InlineData("image/png", "image/png", true)]
    [InlineData("image/png", "IMAGE/PNG", true)]
    [InlineData("image/png", "Image/Png", true)]
    [InlineData("image/png", "image/jpeg", false)]
    [InlineData("image/png", "image/png;image/png", false)]
    [InlineData("image/*", "image/webp", true)]
    [InlineData("image/*", "IMAGE/JPEG", true)]
    [InlineData("image/*", "text/plain", false)]
    [InlineData("image/*foo*png", "image/bar-foo-baz.png", true)]
    [InlineData("image/*foo*png", "IMAGE/FOO/PNG", true)]
    [InlineData("image/*foo*png", "image/bar-baz.png", false)]
    [InlineData("image/p*png", "image/png", false)]
    [InlineData("image/png, image/jpeg, image/webp", "IMAGE/WEBP", true)]
    [InlineData("image/png, image/jpeg, image/webp", "image/gif", false)]
    [InlineData("image/png, ", "text/plain", false)]
    public void IsValid_WildcardAndCaseSensitivityCases_ReturnsExpectedResult(
        string allowedPattern,
        string actualContentType,
        bool expected)
    {
        var attribute = new FileContentTypeAttribute(allowedPattern);
        var file = CreateFileWithContentType(actualContentType);

        attribute.IsValid(file).Should().Be(expected);
    }
}
