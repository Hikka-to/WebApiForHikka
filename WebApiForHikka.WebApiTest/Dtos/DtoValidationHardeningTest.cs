using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.Authorization;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.EmojiGroups;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Episodes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Providers;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserAnimeListTypes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserSettings;
using WebApiForHikka.Dtos.MyOwnValidationAttribute;

namespace WebApiForHikka.Test.Dtos;

public class DtoValidationHardeningTest
{
    [Fact]
    public void JwtTokenContentDto_SerializesAndDeserializesPropertiesWithSystemTextJson()
    {
        var dto = new JwtTokenContentDto
        {
            Email = "user@example.com",
            Id = "12345678-1234-1234-1234-1234567890ab",
            Role = UserStringConstants.UserRole
        };

        var json = JsonSerializer.Serialize(dto);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty(nameof(JwtTokenContentDto.Email)).GetString().Should().Be(dto.Email);
        root.GetProperty(nameof(JwtTokenContentDto.Id)).GetString().Should().Be(dto.Id);
        root.GetProperty(nameof(JwtTokenContentDto.Role)).GetString().Should().Be(dto.Role);

        var deserialized = JsonSerializer.Deserialize<JwtTokenContentDto>(json);
        deserialized.Should().Be(dto);
    }

    [Fact]
    public void RoleValidationAttribute_NullOrNonStringValues_ReturnFalseWithoutThrowing()
    {
        var attribute = new RoleValidationAttribute();

        attribute.IsValid(null).Should().BeFalse();
        attribute.IsValid(42).Should().BeFalse();
        attribute.IsValid(Guid.NewGuid()).Should().BeFalse();
        attribute.IsValid(new object()).Should().BeFalse();
    }

    [Fact]
    public void RoleValidationAttribute_ValidRolesAreCaseInsensitiveAndInvalidRolesReturnFalse()
    {
        var attribute = new RoleValidationAttribute();

        foreach (var role in UserStringConstants.UsersRolesList)
        {
            attribute.IsValid(role).Should().BeTrue();
            attribute.IsValid(role.ToLowerInvariant()).Should().BeTrue();
            attribute.IsValid(role.ToUpperInvariant()).Should().BeTrue();
        }

        attribute.IsValid(string.Empty).Should().BeFalse();
        attribute.IsValid("SuperAdmin").Should().BeFalse();
    }

    [Fact]
    public void FilterPaginationDto_EnforcesFilterAndSortBounds()
    {
        var validDto = new FilterPaginationDto
        {
            Filters = Enumerable.Range(0, 20).Select(_ => new[] { new FilterDto() }).ToList(),
            Sorts = Enumerable.Range(0, 10).Select(_ => new SortDto()).ToList()
        };

        ValidateObject(validDto).Should().BeEmpty();

        var tooManyFilters = new FilterPaginationDto
        {
            Filters = Enumerable.Range(0, 21).Select(_ => new[] { new FilterDto() }).ToList()
        };

        ValidateObject(tooManyFilters).Should().Contain(r => r.MemberNames.Contains(nameof(FilterPaginationDto.Filters)));

        var tooManySorts = new FilterPaginationDto
        {
            Sorts = Enumerable.Range(0, 11).Select(_ => new SortDto()).ToList()
        };

        ValidateObject(tooManySorts).Should().Contain(r => r.MemberNames.Contains(nameof(FilterPaginationDto.Sorts)));
    }

    [Fact]
    public void FilterDtoAndSortDto_EnforceColumnAndSearchTermStringLengths()
    {
        var validFilter = new FilterDto
        {
            Column = new string('a', 128),
            SearchTerm = new string('b', 256)
        };
        ValidateObject(validFilter).Should().BeEmpty();

        var invalidFilter = new FilterDto
        {
            Column = new string('a', 129),
            SearchTerm = new string('b', 257)
        };
        var filterResults = ValidateObject(invalidFilter);
        filterResults.Should().Contain(r => r.MemberNames.Contains(nameof(FilterDto.Column)));
        filterResults.Should().Contain(r => r.MemberNames.Contains(nameof(FilterDto.SearchTerm)));

        var validSort = new SortDto { Column = new string('c', 128) };
        ValidateObject(validSort).Should().BeEmpty();

        var invalidSort = new SortDto { Column = new string('c', 129) };
        ValidateObject(invalidSort).Should().Contain(r => r.MemberNames.Contains(nameof(SortDto.Column)));
    }

    [Theory]
    [InlineData(typeof(UpdateEmojiGroupDto), typeof(EmojiGroup))]
    [InlineData(typeof(UpdateProviderDto), typeof(Provider))]
    [InlineData(typeof(UpdateUserRecommendationDto), typeof(UserRecommendation))]
    [InlineData(typeof(UpdateUserAnimeListTypeDto), typeof(UserAnimeListType))]
    [InlineData(typeof(UpdateEpisodeImageDto), typeof(EpisodeImage))]
    [InlineData(typeof(UpdateReviewLikeDto), typeof(ReviewLike))]
    [InlineData(typeof(UpdateUserSettingDto), typeof(UserSetting))]
    public void UpdateDtos_HaveExpectedModelMetadataTypeAttribute(Type dtoType, Type expectedEntityType)
    {
        var attribute = dtoType.GetCustomAttribute<ModelMetadataTypeAttribute>();

        attribute.Should().NotBeNull();
        attribute!.MetadataType.Should().Be(expectedEntityType);
    }

    private static List<ValidationResult> ValidateObject(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
