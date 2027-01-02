using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.SharedFunction.Filtering;
using WebApiForHikka.SharedFunction.JwtTokenFactories;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.Test.Shared;
using WebApiForHikka.WebApi.Extensions;
using WebApiForHikka.WebApi.Middlewares;

namespace WebApiForHikka.Test.Security;

public class SecurityHardeningPhase4Test : SharedTest
{
    private const string ValidJwtKey = "0123456789abcdef0123456789abcdef";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("short-key-under-32-bytes")]
    [InlineData("0123456789abcdef0123456789abcde")] // 31 bytes
    [InlineData("REPLACE_WITH_AT_LEAST_32_CHAR_JWT_SECRET")]
    [InlineData("replace_with_lowercase_placeholder_secret_12345")]
    public void AddJwtAuthentication_RejectsMissingShortOrPlaceholderJwtKey(string? jwtKey)
    {
        var config = CreateJwtConfiguration(jwtKey);
        var services = new ServiceCollection();

        var act = () => services.AddJwtAuthentication(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{AppSettingsStringConstants.JwtKey}*");
    }

    [Fact]
    public void AddJwtAuthentication_AcceptsValid32ByteJwtKey()
    {
        var config = CreateJwtConfiguration(ValidJwtKey);
        var services = new ServiceCollection();

        var act = () => services.AddJwtAuthentication(config);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("short-key-under-32-bytes")]
    [InlineData("0123456789abcdef0123456789abcde")] // 31 bytes
    [InlineData("REPLACE_WITH_AT_LEAST_32_CHAR_JWT_SECRET")]
    [InlineData("replace_with_lowercase_placeholder_secret_12345")]
    public async Task JwtTokenFactory_RejectsMissingShortOrPlaceholderJwtKey(string? jwtKey)
    {
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<User>>();
        var config = CreateJwtConfiguration(jwtKey);
        var factory = new JwtTokenFactory(claimsFactory.Object);

        var act = () => factory.GetJwtTokenAsync(GetUserModels.GetSample(), config);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{AppSettingsStringConstants.JwtKey}*");
    }

    [Fact]
    public async Task JwtTokenFactory_AcceptsValid32ByteJwtKey()
    {
        var user = GetUserModels.GetSample();
        user.Id = Guid.NewGuid();

        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<User>>();
        claimsFactory
            .Setup(f => f.CreateAsync(user))
            .ReturnsAsync(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())])));

        var config = CreateJwtConfiguration(ValidJwtKey);
        var factory = new JwtTokenFactory(claimsFactory.Object);

        var token = await factory.GetJwtTokenAsync(user, config);

        token.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("12345", false)]
    [InlineData("123456", false)]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    [InlineData("SecurePass123!", true)]
    public void SimplePasswordRegExpression_RequiresAtLeastEightCharacters(string password, bool expectedMatch)
    {
        Regex.IsMatch(password, UserStringConstants.SimplePasswordRegExpression).Should().Be(expectedMatch);
        UserStringConstants.SimplePasswordErrorMessage.Should().Contain("8");
    }

    [Fact]
    public async Task UserRepository_RegisterAsync_ThrowsDescriptiveInvalidOperationExceptionOnShortPassword()
    {
        using var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        var act = () => userRepository.RegisterAsync(testUser, "1234567", CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*8*");
    }

    [Fact]
    public void FilterPaginationDto_CapsInnerOrGroupAndTotalFilters()
    {
        var validBoundaryDto = new FilterPaginationDto
        {
            Filters =
            [
                Enumerable.Range(0, 20).Select(_ => new FilterDto()).ToList(),
                Enumerable.Range(0, 20).Select(_ => new FilterDto()).ToList(),
                Enumerable.Range(0, 10).Select(_ => new FilterDto()).ToList()
            ]
        };
        ValidateObject(validBoundaryDto).Should().BeEmpty();

        var tooManyInInnerGroup = new FilterPaginationDto
        {
            Filters =
            [
                Enumerable.Range(0, 21).Select(_ => new FilterDto()).ToList()
            ]
        };
        ValidateObject(tooManyInInnerGroup)
            .Should().Contain(r => r.MemberNames.Contains(nameof(FilterPaginationDto.Filters)));

        var tooManyTotalFilters = new FilterPaginationDto
        {
            Filters =
            [
                Enumerable.Range(0, 20).Select(_ => new FilterDto()).ToList(),
                Enumerable.Range(0, 20).Select(_ => new FilterDto()).ToList(),
                Enumerable.Range(0, 11).Select(_ => new FilterDto()).ToList()
            ]
        };
        ValidateObject(tooManyTotalFilters)
            .Should().Contain(r => r.MemberNames.Contains(nameof(FilterPaginationDto.Filters)));
    }

    [Theory]
    [InlineData(typeof(ArgumentException), "Value 'abc' could not be parsed as 'Int32'.")]
    [InlineData(typeof(FormatException), "Input string was not in a correct format.")]
    public async Task GlobalExceptionHandlerMiddleware_MapsParseExceptionsTo400ProblemJson(
        Type exceptionType,
        string message)
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(loggerMock.Object);

        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-400-test"
        };
        context.Request.Path = "/api/v1/anime";
        context.Response.Body = new MemoryStream();

        var exception = (Exception)Activator.CreateInstance(exceptionType, message)!;

        await middleware.InvokeAsync(context, _ => throw exception);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.ContentType.Should().StartWith("application/problem+json");

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problemDetails = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        problemDetails.Should().NotBeNull();
        problemDetails!.Status.Should().Be(StatusCodes.Status400BadRequest);
        problemDetails.Title.Should().Be("Bad Request");
        problemDetails.Instance.Should().Be("/api/v1/anime");
        problemDetails.Detail.Should().Be(message);
        problemDetails.Extensions.Should().ContainKey("traceId");
    }

    [Theory]
    [InlineData(nameof(User.Email))]
    [InlineData(nameof(User.EmailConfirmed))]
    [InlineData(nameof(User.TelegramId))]
    [InlineData(nameof(User.TelegramUrl))]
    public void SensitiveUserColumnsFilteringTransform_BlocksUserPiiFieldsOnUserAndCrossEntityPaths(string piiField)
    {
        using var dbContext = GetDatabaseContext();
        var userEntityType = dbContext.Model.FindEntityType(typeof(User))!;
        var commentEntityType = dbContext.Model.FindEntityType(typeof(Comment))!;

        var userFilterPaths = FilterColumnSelector.GetColumns(userEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();
        var userSortPaths = SortColumnSelector.GetColumns(userEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();

        userFilterPaths.Should().NotContain(piiField);
        userSortPaths.Should().NotContain(piiField);

        var navPath = $"{nameof(Comment.User)}.{piiField}";
        var commentFilterPaths = FilterColumnSelector.GetColumns(commentEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();
        var commentSortPaths = SortColumnSelector.GetColumns(commentEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();

        commentFilterPaths.Should().NotContain(navPath);
        commentSortPaths.Should().NotContain(navPath);
    }

    private static IConfiguration CreateJwtConfiguration(string? jwtKey)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AppSettingsStringConstants.JwtKey] = jwtKey,
                [AppSettingsStringConstants.JwtIssuer] = "hikka-test-issuer",
                [AppSettingsStringConstants.JwtAudience] = "hikka-test-audience"
            })
            .Build();
    }

    private static List<ValidationResult> ValidateObject(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
