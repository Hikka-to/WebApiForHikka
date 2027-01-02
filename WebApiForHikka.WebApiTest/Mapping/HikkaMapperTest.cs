using System.Reflection;
using FluentAssertions;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.Relation.AnimeRatings;
using WebApiForHikka.Dtos.Dto.Relation.Notifications;
using WebApiForHikka.Dtos.Dto.Relation.Relateds;
using WebApiForHikka.Dtos.Dto.Relation.Seasons;
using WebApiForHikka.Dtos.Dto.Relation.UserAnimeLists;
using WebApiForHikka.Dtos.Dto.Relation.WatchUserHistories;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.Dtos.Dto.Users;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Episodes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Reviews;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.LanguageMediaplayers;
using WebApiForHikka.Dtos.MyOwnValidationAttribute;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.WebApi.Helpers;

namespace WebApiForHikka.Test.Mapping;

public class HikkaMapperTest
{
    private readonly IHikkaMapper _mapper = new HikkaMapper();

    [Fact]
    public void Map_ReturnsNull_WhenSourceIsNull()
    {
        _mapper.Map<GetUserDto>(null).Should().BeNull();
        _mapper.Map<GetPublicUserDto>(null).Should().BeNull();
        _mapper.Map<List<GetEpisodeImageDto>>(null).Should().BeNull();
    }

    [Fact]
    public void Map_ThrowsNotSupportedException_WhenMappingIsNotConfigured()
    {
        var act = () => _mapper.Map<GetPublicUserDto>("unsupported-source");
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Map_FilterPaginationDto_MapsNestedFiltersAndSorts()
    {
        var dto = new FilterPaginationDto
        {
            PageNumber = 2,
            PageSize = 25,
            Filters =
            [
                [
                    new FilterDto
                    {
                        Column = "Name",
                        SearchTerm = "Naruto",
                        FilterType = FilterType.Like
                    }
                ]
            ],
            Sorts =
            [
                new SortDto
                {
                    Column = "Id",
                    SortOrder = SortOrder.Desc
                }
            ]
        };

        var result = _mapper.Map<FilterPagination>(dto);

        result.PageNumber.Should().Be(2);
        result.PageSize.Should().Be(25);
        var filterGroups = result.Filters.Select(g => g.ToList()).ToList();
        filterGroups.Should().HaveCount(1);
        filterGroups[0].Should().HaveCount(1);
        filterGroups[0][0].Column.Should().Be("Name");
        filterGroups[0][0].SearchTerm.Should().Be("Naruto");
        filterGroups[0][0].FilterType.Should().Be(FilterType.Like);
        var sorts = result.Sorts.ToList();
        sorts.Should().HaveCount(1);
        sorts[0].Column.Should().Be("Id");
        sorts[0].SortOrder.Should().Be(SortOrder.Desc);
    }

    [Fact]
    public void Map_EpisodeImage_MapsPathToImageUrl_AndMapsCollectionsToList()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var images = new List<EpisodeImage>
        {
            new() { Id = id1, Path = "episodes/ep1.png", Width = 1920, Height = 1080, Colors = [1, 2], Episode = null! },
            new() { Id = id2, Path = "episodes/ep2.png", Width = 1280, Height = 720, Colors = [3], Episode = null! }
        };

        var singleDto = _mapper.Map<GetEpisodeImageDto>(images[0]);
        singleDto.Id.Should().Be(id1);
        singleDto.ImageUrl.Should().Be("episodes/ep1.png");
        singleDto.Width.Should().Be(1920);
        singleDto.Height.Should().Be(1080);

        var listDto = _mapper.Map<List<GetEpisodeImageDto>>(images);
        listDto.Should().HaveCount(2);
        listDto[0].ImageUrl.Should().Be("episodes/ep1.png");
        listDto[1].ImageUrl.Should().Be("episodes/ep2.png");
    }

    [Fact]
    public void RelatedDtos_MapAnimeIdAndAnimeGroupId_ToFirstIdAndSecondId()
    {
        var animeId = Guid.NewGuid();
        var animeGroupId = Guid.NewGuid();
        var relatedTypeId = Guid.NewGuid();

        var createDto = new CreateRelatedDto
        {
            AnimeId = animeId,
            AnimeGroupId = animeGroupId,
            RelatedTypeId = relatedTypeId
        };

        var created = _mapper.Map<Related>(createDto);
        created.FirstId.Should().Be(animeId);
        created.SecondId.Should().Be(animeGroupId);

        created.RelatedType = new RelatedType { Id = relatedTypeId, Name = "Sequel" };
        var getDto = _mapper.Map<GetRelatedDto>(created);
        getDto.AnimeId.Should().Be(animeId);
        getDto.AnimeGroupId.Should().Be(animeGroupId);
        getDto.RelatedTypeId.Should().Be(relatedTypeId);
    }

    [Fact]
    public void SeasonDtos_MapAnimeIdAndAnimeGroupId_ToFirstIdAndSecondId()
    {
        var animeId = Guid.NewGuid();
        var animeGroupId = Guid.NewGuid();

        var createDto = new CreateSeasonDto
        {
            AnimeId = animeId,
            AnimeGroupId = animeGroupId,
            Name = "Season 1"
        };

        var created = _mapper.Map<Season>(createDto);
        created.FirstId.Should().Be(animeId);
        created.SecondId.Should().Be(animeGroupId);
        created.Name.Should().Be("Season 1");

        var updateId = Guid.NewGuid();
        var updateDto = new UpdateSeasonDto
        {
            Id = updateId,
            AnimeId = animeId,
            AnimeGroupId = animeGroupId,
            Name = "Season 2"
        };

        var updated = _mapper.Map<Season>(updateDto);
        updated.Id.Should().Be(updateId);
        updated.FirstId.Should().Be(animeId);
        updated.SecondId.Should().Be(animeGroupId);
        updated.Name.Should().Be("Season 2");
    }

    [Fact]
    public void UserAnimeListDtos_MapUserIdAndAnimeId_ToFirstIdAndSecondId()
    {
        var userId = Guid.NewGuid();
        var animeId = Guid.NewGuid();
        var listTypeId = Guid.NewGuid();

        var createDto = new CreateUserAnimeListDto
        {
            UserId = userId,
            AnimeId = animeId,
            UserAnimeListTypeId = listTypeId,
            IsFavorite = true
        };

        var created = _mapper.Map<UserAnimeList>(createDto);
        created.FirstId.Should().Be(userId);
        created.SecondId.Should().Be(animeId);
        created.IsFavorite.Should().BeTrue();

        var updateId = Guid.NewGuid();
        var updateDto = new UpdateUserAnimeListDto
        {
            Id = updateId,
            UserId = userId,
            AnimeId = animeId,
            UserAnimeListTypeId = listTypeId,
            IsFavorite = false
        };

        var updated = _mapper.Map<UserAnimeList>(updateDto);
        updated.Id.Should().Be(updateId);
        updated.FirstId.Should().Be(userId);
        updated.SecondId.Should().Be(animeId);
        updated.IsFavorite.Should().BeFalse();
    }

    [Fact]
    public void UserWatchHistoryDtos_MapUserIdAndEpisodeId_ToFirstIdAndSecondId()
    {
        var userId = Guid.NewGuid();
        var episodeId = Guid.NewGuid();

        var createDto = new CreateUserWatchHistoryDto
        {
            UserId = userId,
            EpisodeId = episodeId,
            ProgressTime = 120
        };

        var created = _mapper.Map<UserWatchHistory>(createDto);
        created.FirstId.Should().Be(userId);
        created.SecondId.Should().Be(episodeId);
        created.ProgressTime.Should().Be(120);

        var updateId = Guid.NewGuid();
        var updateDto = new UpdateUserWatchHistoryDto
        {
            Id = updateId,
            UserId = userId,
            EpisodeId = episodeId,
            ProgressTime = 240
        };

        var updated = _mapper.Map<UserWatchHistory>(updateDto);
        updated.Id.Should().Be(updateId);
        updated.FirstId.Should().Be(userId);
        updated.SecondId.Should().Be(episodeId);
        updated.ProgressTime.Should().Be(240);
    }

    [Fact]
    public void NotificationDtos_MapUserIdAndAnimeId_ToFirstIdAndSecondId()
    {
        var userId = Guid.NewGuid();
        var animeId = Guid.NewGuid();
        var resourceId = Guid.NewGuid();

        var createDto = new CreateNotificationDto
        {
            UserId = userId,
            AnimeId = animeId,
            ResourceId = resourceId
        };

        var created = _mapper.Map<Notification>(createDto);
        created.FirstId.Should().Be(userId);
        created.SecondId.Should().Be(animeId);

        var updateId = Guid.NewGuid();
        var updateDto = new UpdateNotificationDto
        {
            Id = updateId,
            UserId = userId,
            AnimeId = animeId,
            ResourceId = resourceId
        };

        var updated = _mapper.Map<Notification>(updateDto);
        updated.Id.Should().Be(updateId);
        updated.FirstId.Should().Be(userId);
        updated.SecondId.Should().Be(animeId);
    }

    [Fact]
    public void User_MapsAvatarPathAndBackdropPath_ToGetPublicUserDtoAndGetUserDtoUrls()
    {
        var user = GetUserModels.GetSample();
        user.AvatarPath = "avatars/user-avatar.png";
        user.BackdropPath = "backdrops/user-backdrop.png";

        var publicDto = _mapper.Map<GetPublicUserDto>(user);
        publicDto.AvatarUrl.Should().Be("avatars/user-avatar.png");
        publicDto.BackdropUrl.Should().Be("backdrops/user-backdrop.png");

        var userDto = _mapper.Map<GetUserDto>(user);
        userDto.AvatarUrl.Should().Be("avatars/user-avatar.png");
        userDto.BackdropUrl.Should().Be("backdrops/user-backdrop.png");
    }

    [Fact]
    public void EntityValidationAttributes_TargetExpectedEntities()
    {
        typeof(UpdateLanguageMediaplayerDto)
            .GetProperty(nameof(UpdateLanguageMediaplayerDto.MediaplayerId))!
            .GetCustomAttribute<EntityValidationAttribute<Mediaplayer>>()
            .Should().NotBeNull();

        typeof(UpdateLanguageMediaplayerDto)
            .GetProperty(nameof(UpdateLanguageMediaplayerDto.MediaplayerId))!
            .GetCustomAttribute<EntityValidationAttribute<LanguageMediaplayer>>()
            .Should().BeNull();

        typeof(CreateReviewDto)
            .GetProperty(nameof(CreateReviewDto.AnimeRatingId))!
            .GetCustomAttribute<EntityValidationAttribute<AnimeRating>>()
            .Should().NotBeNull();

        typeof(CreateReviewDto)
            .GetProperty(nameof(CreateReviewDto.AnimeRatingId))!
            .GetCustomAttribute<EntityValidationAttribute<Review>>()
            .Should().BeNull();

        typeof(UpdateReviewDto)
            .GetProperty(nameof(UpdateReviewDto.AnimeRatingId))!
            .GetCustomAttribute<EntityValidationAttribute<AnimeRating>>()
            .Should().NotBeNull();

        typeof(UpdateReviewDto)
            .GetProperty(nameof(UpdateReviewDto.AnimeRatingId))!
            .GetCustomAttribute<EntityValidationAttribute<Review>>()
            .Should().BeNull();

        typeof(CreateUserAnimeListDto)
            .GetProperty(nameof(CreateUserAnimeListDto.UserId))!
            .GetCustomAttribute<EntityValidationAttribute<User>>()
            .Should().NotBeNull();

        typeof(CreateUserAnimeListDto)
            .GetProperty(nameof(CreateUserAnimeListDto.AnimeId))!
            .GetCustomAttribute<EntityValidationAttribute<Anime>>()
            .Should().NotBeNull();

        typeof(UpdateUserAnimeListDto)
            .GetProperty(nameof(UpdateUserAnimeListDto.UserAnimeListTypeId))!
            .GetCustomAttribute<EntityValidationAttribute<UserAnimeListType>>()
            .Should().NotBeNull();
    }

    [Fact]
    public void AnimeRating_ReviewId_MapsBothNullAndNonNullValues()
    {
        var userId = Guid.NewGuid();
        var animeId = Guid.NewGuid();
        var reviewId = Guid.NewGuid();

        var createWithoutReview = new CreateAnimeRatingDto
        {
            UserId = userId,
            AnimeId = animeId,
            ReviewId = null,
            Number = 8
        };

        var ratingWithoutReview = _mapper.Map<AnimeRating>(createWithoutReview);
        ratingWithoutReview.FirstId.Should().Be(userId);
        ratingWithoutReview.SecondId.Should().Be(animeId);
        ratingWithoutReview.ReviewId.Should().BeNull();
        ratingWithoutReview.Number.Should().Be(8);

        var getDtoWithoutReview = _mapper.Map<GetAnimeRatingDto>(ratingWithoutReview);
        getDtoWithoutReview.ReviewId.Should().BeNull();
        getDtoWithoutReview.UserId.Should().Be(userId);
        getDtoWithoutReview.AnimeId.Should().Be(animeId);

        var updateWithReview = new UpdateAnimeRatingDto
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AnimeId = animeId,
            ReviewId = reviewId,
            Number = 9
        };

        var ratingWithReview = _mapper.Map<AnimeRating>(updateWithReview);
        ratingWithReview.FirstId.Should().Be(userId);
        ratingWithReview.SecondId.Should().Be(animeId);
        ratingWithReview.ReviewId.Should().Be(reviewId);
        ratingWithReview.Number.Should().Be(9);

        var getDtoWithReview = _mapper.Map<GetAnimeRatingDto>(ratingWithReview);
        getDtoWithReview.ReviewId.Should().Be(reviewId);
    }
}
