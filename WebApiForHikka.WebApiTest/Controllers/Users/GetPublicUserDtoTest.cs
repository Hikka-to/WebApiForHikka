using AutoMapper;
using FluentAssertions;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Dtos.Dto.Relation.UserAnimeLists;
using WebApiForHikka.Dtos.Dto.Relation.WatchUserHistories;
using WebApiForHikka.Dtos.Dto.Users;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.CommentReports;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Comments;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.WebApi.Helpers;

namespace WebApiForHikka.Test.Controllers.Users;

public class GetPublicUserDtoTest
{
    [Fact]
    public void GetPublicUserDto_ShouldOnlyExposePublicNonPiiProperties()
    {
        var propertyNames = typeof(GetPublicUserDto)
            .GetProperties()
            .Select(p => p.Name)
            .ToArray();

        propertyNames.Should().BeEquivalentTo(
        [
            nameof(GetPublicUserDto.Id),
            nameof(GetPublicUserDto.UserName),
            nameof(GetPublicUserDto.Name),
            nameof(GetPublicUserDto.AvatarUrl),
            nameof(GetPublicUserDto.BackdropUrl),
            nameof(GetPublicUserDto.StatusText),
            nameof(GetPublicUserDto.StatusIcon)
        ]);

        propertyNames.Should().NotContain([
            "Email",
            "Roles",
            "UserSetting",
            "AllowAdult",
            "LastSeenAt",
            "PasswordHash",
            "PhoneNumber",
            "TelegramId",
            "TelegramUrl"
        ]);
    }

    [Fact]
    public void AutoMapper_MapsUserToGetPublicUserDto_WithoutExposingPii()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfiles>());
        var mapper = config.CreateMapper();

        var user = GetUserModels.GetSample();
        user.Id = Guid.NewGuid();
        user.UserName = "public_user";
        user.Email = "private@example.com";

        var dto = mapper.Map<GetPublicUserDto>(user);

        dto.Should().NotBeNull();
        dto.Id.Should().Be(user.Id);
        dto.UserName.Should().Be(user.UserName);
        dto.Name.Should().Be(user.Name);
        dto.StatusText.Should().Be(user.StatusText);
        dto.StatusIcon.Should().Be(user.StatusIcon);
    }

    [Theory]
    [InlineData(typeof(GetCommentDto))]
    [InlineData(typeof(GetUserRecommendationDto))]
    [InlineData(typeof(GetReviewLikeDto))]
    [InlineData(typeof(GetCommentReportDto))]
    [InlineData(typeof(GetUserAnimeListDto))]
    [InlineData(typeof(GetUserWatchHistoryDto))]
    public void PublicCommunityDtos_ShouldEmbedGetPublicUserDtoInsteadOfGetUserDto(Type dtoType)
    {
        var userProperty = dtoType.GetProperty("User");

        userProperty.Should().NotBeNull();
        userProperty!.PropertyType.Should().Be(typeof(GetPublicUserDto));
    }
}
