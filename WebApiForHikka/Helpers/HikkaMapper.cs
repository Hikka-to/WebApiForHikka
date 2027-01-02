using System.Collections;
using Riok.Mapperly.Abstractions;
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
using WebApiForHikka.Dtos.Dto.SeoAdditions;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.Dtos.Dto.Users;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AlternativeNames;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AnimeGroups;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AnimeVideoKinds;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AnimeVideos;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.CommentLikes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.CommentReports;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.CommentReportTypes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Comments;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.EmojiGroups;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Episodes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.ExternalLinks;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Mediaplayers;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Providers;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.RelatedTypes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Resources;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Reviews;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.SearchHistories;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserAnimeListTypes;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserSettings;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Animes;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Characters;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Collections;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Countries;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Dubs;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Episodes;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Formats;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Kinds;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.LanguageMediaplayers;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Languages;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Periods;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.RestrictedRatings;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Sources;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Statuses;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Studios;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Tags;

namespace WebApiForHikka.WebApi.Helpers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
public partial class HikkaMapper : IHikkaMapper
{
    [ObjectFactory]
    private static T CreateInstance<T>() => Activator.CreateInstance<T>();

    [UserMapping(Default = false)]
    private static Guid? MapNullableTagId(Tag? model) => model?.Id;

    [UserMapping(Default = false)]
    private static Guid MapAnimeId(Anime? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapAnimeVideoKindId(AnimeVideoKind? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapRelatedTypeId(RelatedType? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapEpisodeId(Episode? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapCommentableId(Commentable? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapCommentId(Comment? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapUserId(User? model) => model?.Id ?? Guid.Empty;

    [UserMapping(Default = false)]
    private static Guid MapResourceId(Resource? model) => model?.Id ?? Guid.Empty;

    public TDestination Map<TDestination>(object? source)
    {
        if (source is null)
            return default!;

        var destType = typeof(TDestination);

        if (destType.IsGenericType && destType.GetGenericTypeDefinition() == typeof(List<>) && source is IEnumerable enumerable)
        {
            var elementType = destType.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(destType)!;
            foreach (var item in enumerable)
            {
                list.Add(item is null ? null : MapObject(item, elementType));
            }

            return (TDestination)list;
        }

        return (TDestination)MapObject(source, destType);
    }

    private object MapObject(object source, Type destType)
    {
        return source switch
        {
            // Shared
            FilterPaginationDto s when destType == typeof(FilterPagination) => MapToFilterPagination(s),
            FilterDto s when destType == typeof(Filter) => MapToFilter(s),
            SortDto s when destType == typeof(Sort) => MapToSort(s),

            // User
            User s when destType == typeof(GetUserDto) => MapToGetUserDto(s)!,
            User s when destType == typeof(GetPublicUserDto) => MapToGetPublicUserDto(s)!,
            User s when destType == typeof(UpdateUserDto) => MapToUpdateUserDto(s)!,
            UpdateUserDto s when destType == typeof(User) => MapToUser(s)!,

            // SeoAddition
            SeoAddition s when destType == typeof(GetSeoAdditionDto) => MapToGetSeoAdditionDto(s)!,
            CreateSeoAdditionDto s when destType == typeof(SeoAddition) => MapToSeoAddition(s)!,
            UpdateSeoAdditionDto s when destType == typeof(SeoAddition) => MapToSeoAddition(s)!,

            // Status
            Status s when destType == typeof(GetStatusDto) => MapToGetStatusDto(s)!,
            CreateStatusDto s when destType == typeof(Status) => MapToStatus(s)!,
            UpdateStatusDto s when destType == typeof(Status) => MapToStatus(s)!,

            // Source
            Source s when destType == typeof(GetSourceDto) => MapToGetSourceDto(s)!,
            CreateSourceDto s when destType == typeof(Source) => MapToSource(s)!,
            UpdateSourceDto s when destType == typeof(Source) => MapToSource(s)!,

            // RestrictedRating
            RestrictedRating s when destType == typeof(GetRestrictedRatingDto) => MapToGetRestrictedRatingDto(s)!,
            CreateRestrictedRatingDto s when destType == typeof(RestrictedRating) => MapToRestrictedRating(s)!,
            UpdateRestrictedRatingDto s when destType == typeof(RestrictedRating) => MapToRestrictedRating(s)!,

            // Period
            Period s when destType == typeof(GetPeriodDto) => MapToGetPeriodDto(s)!,
            CreatePeriodDto s when destType == typeof(Period) => MapToPeriod(s)!,
            UpdatePeriodDto s when destType == typeof(Period) => MapToPeriod(s)!,

            // Kind
            Kind s when destType == typeof(GetKindDto) => MapToGetKindDto(s)!,
            CreateKindDto s when destType == typeof(Kind) => MapToKind(s)!,
            UpdateKindDto s when destType == typeof(Kind) => MapToKind(s)!,

            // Format
            Format s when destType == typeof(GetFormatDto) => MapToGetFormatDto(s)!,
            CreateFormatDto s when destType == typeof(Format) => MapToFormat(s)!,
            UpdateFormatDto s when destType == typeof(Format) => MapToFormat(s)!,

            // Tag
            Tag s when destType == typeof(GetTagDto) => MapToGetTagDto(s)!,
            CreateTagDto s when destType == typeof(Tag) => MapToTag(s)!,
            UpdateTagDto s when destType == typeof(Tag) => MapToTag(s)!,

            // Country
            Country s when destType == typeof(GetCountryDto) => MapToGetCountryDto(s)!,
            CreateCountryDto s when destType == typeof(Country) => MapToCountry(s)!,
            UpdateCountryDto s when destType == typeof(Country) => MapToCountry(s)!,

            // Studio
            Studio s when destType == typeof(GetStudioDto) => MapToGetStudioDto(s)!,
            CreateStudioDto s when destType == typeof(Studio) => MapToStudio(s)!,
            UpdateStudioDto s when destType == typeof(Studio) => MapToStudio(s)!,

            // Dub
            Dub s when destType == typeof(GetDubDto) => MapToGetDubDto(s)!,
            CreateDubDto s when destType == typeof(Dub) => MapToDub(s)!,
            UpdateDubDto s when destType == typeof(Dub) => MapToDub(s)!,

            // Mediaplayer
            Mediaplayer s when destType == typeof(GetMediaplayerDto) => MapToGetMediaplayerDto(s)!,
            CreateMediaplayerDto s when destType == typeof(Mediaplayer) => MapToMediaplayer(s)!,
            UpdateMediaplayerDto s when destType == typeof(Mediaplayer) => MapToMediaplayer(s)!,

            // Anime
            Anime s when destType == typeof(GetLightAnimeDto) => MapToGetLightAnimeDto(s)!,
            Anime s when destType == typeof(GetAnimeDto) => MapToGetAnimeDto(s)!,
            CreateAnimeDto s when destType == typeof(Anime) => MapToAnime(s)!,
            UpdateAnimeDto s when destType == typeof(Anime) => MapToAnime(s)!,

            // AnimeBackdrop
            AnimeBackdrop s when destType == typeof(GetAnimeBackdropDto) => MapToGetAnimeBackdropDto(s)!,
            CreateAnimeBackdropDto s when destType == typeof(AnimeBackdrop) => MapToAnimeBackdrop(s),
            UpdateAnimeBackdropDto s when destType == typeof(AnimeBackdrop) => MapToAnimeBackdrop(s)!,

            // AnimeVideoKind
            AnimeVideoKind s when destType == typeof(GetAnimeVideoKindDto) => MapToGetAnimeVideoKindDto(s)!,
            CreateAnimeVideoKindDto s when destType == typeof(AnimeVideoKind) => MapToAnimeVideoKind(s)!,
            UpdateAnimeVideoKindDto s when destType == typeof(AnimeVideoKind) => MapToAnimeVideoKind(s)!,

            // AnimeVideo
            AnimeVideo s when destType == typeof(GetAnimeVideoDto) => MapToGetAnimeVideoDto(s)!,
            CreateAnimeVideoDto s when destType == typeof(AnimeVideo) => MapToAnimeVideo(s)!,
            UpdateAnimeVideoDto s when destType == typeof(AnimeVideo) => MapToAnimeVideo(s)!,

            // AlternativeName
            AlternativeName s when destType == typeof(GetAlternativeNameDto) => MapToGetAlternativeNameDto(s)!,
            CreateAlternativeNameDto s when destType == typeof(AlternativeName) => MapToAlternativeName(s)!,
            UpdateAlternativeNameDto s when destType == typeof(AlternativeName) => MapToAlternativeName(s)!,

            // ExternalLink
            ExternalLink s when destType == typeof(GetExternalLinkDto) => MapToGetExternalLinkDto(s)!,
            CreateExternalLinkDto s when destType == typeof(ExternalLink) => MapToExternalLink(s)!,
            UpdateExternalLinkDto s when destType == typeof(ExternalLink) => MapToExternalLink(s)!,

            // RelatedType
            RelatedType s when destType == typeof(GetRelatedTypeDto) => MapToGetRelatedTypeDto(s)!,
            CreateRelatedTypeDto s when destType == typeof(RelatedType) => MapToRelatedType(s)!,
            UpdateRelatedTypeDto s when destType == typeof(RelatedType) => MapToRelatedType(s)!,

            // AnimeGroup
            AnimeGroup s when destType == typeof(GetAnimeGroupDto) => MapToGetAnimeGroupDto(s)!,
            CreateAnimeGroupDto s when destType == typeof(AnimeGroup) => MapToAnimeGroup(s)!,
            UpdateAnimeGroupDto s when destType == typeof(AnimeGroup) => MapToAnimeGroup(s)!,

            // Related
            Related s when destType == typeof(GetRelatedDto) => MapToGetRelatedDto(s)!,
            CreateRelatedDto s when destType == typeof(Related) => MapToRelated(s)!,
            UpdateRelatedDto s when destType == typeof(Related) => MapToRelated(s)!,

            // Season
            Season s when destType == typeof(GetSeasonDto) => MapToGetSeasonDto(s)!,
            CreateSeasonDto s when destType == typeof(Season) => MapToSeason(s)!,
            UpdateSeasonDto s when destType == typeof(Season) => MapToSeason(s)!,

            // Episode
            Episode s when destType == typeof(GetEpisodeDto) => MapToGetEpisodeDto(s)!,
            CreateEpisodeDto s when destType == typeof(Episode) => MapToEpisode(s)!,
            UpdateEpisodeDto s when destType == typeof(Episode) => MapToEpisode(s)!,

            // EpisodeImage
            EpisodeImage s when destType == typeof(GetEpisodeImageDto) => MapToGetEpisodeImageDto(s)!,
            CreateEpisodeImageDto s when destType == typeof(EpisodeImage) => MapToEpisodeImage(s),
            UpdateEpisodeImageDto s when destType == typeof(EpisodeImage) => MapToEpisodeImage(s)!,

            // Collection
            Collection s when destType == typeof(GetCollectionDto) => MapToGetCollectionDto(s)!,
            CreateCollectionDto s when destType == typeof(Collection) => MapToCollection(s)!,
            UpdateCollectionDto s when destType == typeof(Collection) => MapToCollection(s)!,

            // Language
            Language s when destType == typeof(GetLanguageDto) => MapToGetLanguageDto(s)!,
            CreateLanguageDto s when destType == typeof(Language) => MapToLanguage(s)!,
            UpdateLanguageDto s when destType == typeof(Language) => MapToLanguage(s)!,

            // Comment
            Comment s when destType == typeof(GetCommentDto) => MapToGetCommentDto(s)!,
            CreateCommentDto s when destType == typeof(Comment) => MapToComment(s)!,
            UpdateCommentDto s when destType == typeof(Comment) => MapToComment(s)!,

            // LanguageMediaplayer
            LanguageMediaplayer s when destType == typeof(GetLanguageMediaplayerDto) => MapToGetLanguageMediaplayerDto(s)!,
            CreateLanguageMediaplayerDto s when destType == typeof(LanguageMediaplayer) => MapToLanguageMediaplayer(s)!,
            UpdateLanguageMediaplayerDto s when destType == typeof(LanguageMediaplayer) => MapToLanguageMediaplayer(s)!,

            // Provider
            Provider s when destType == typeof(GetProviderDto) => MapToGetProviderDto(s)!,
            CreateProviderDto s when destType == typeof(Provider) => MapToProvider(s)!,
            UpdateProviderDto s when destType == typeof(Provider) => MapToProvider(s)!,

            // UserSetting
            UserSetting s when destType == typeof(GetUserSettingDto) => MapToGetUserSettingDto(s)!,
            CreateUserSettingDto s when destType == typeof(UserSetting) => MapToUserSetting(s)!,
            UpdateUserSettingDto s when destType == typeof(UserSetting) => MapToUserSetting(s)!,

            // EmojiGroup
            EmojiGroup s when destType == typeof(GetEmojiGroupDto) => MapToGetEmojiGroupDto(s)!,
            CreateEmojiGroupDto s when destType == typeof(EmojiGroup) => MapToEmojiGroup(s)!,
            UpdateEmojiGroupDto s when destType == typeof(EmojiGroup) => MapToEmojiGroup(s)!,

            // UserAnimeListType
            UserAnimeListType s when destType == typeof(GetUserAnimeListTypeDto) => MapToGetUserAnimeListTypeDto(s)!,
            CreateUserAnimeListTypeDto s when destType == typeof(UserAnimeListType) => MapToUserAnimeListType(s)!,
            UpdateUserAnimeListTypeDto s when destType == typeof(UserAnimeListType) => MapToUserAnimeListType(s)!,

            // UserAnimeList
            UserAnimeList s when destType == typeof(GetUserAnimeListDto) => MapToGetUserAnimeListDto(s)!,
            CreateUserAnimeListDto s when destType == typeof(UserAnimeList) => MapToUserAnimeList(s)!,
            UpdateUserAnimeListDto s when destType == typeof(UserAnimeList) => MapToUserAnimeList(s)!,

            // AnimeRating
            AnimeRating s when destType == typeof(GetAnimeRatingDto) => MapToGetAnimeRatingDto(s)!,
            CreateAnimeRatingDto s when destType == typeof(AnimeRating) => MapToAnimeRating(s)!,
            UpdateAnimeRatingDto s when destType == typeof(AnimeRating) => MapToAnimeRating(s)!,

            // CommentReportType
            CommentReportType s when destType == typeof(GetCommentReportTypeDto) => MapToGetCommentReportTypeDto(s)!,
            CreateCommentReportTypeDto s when destType == typeof(CommentReportType) => MapToCommentReportType(s)!,
            UpdateCommentReportTypeDto s when destType == typeof(CommentReportType) => MapToCommentReportType(s)!,

            // CommentReport
            CommentReport s when destType == typeof(GetCommentReportDto) => MapToGetCommentReportDto(s)!,
            CreateCommentReportDto s when destType == typeof(CommentReport) => MapToCommentReport(s)!,
            UpdateCommentReportDto s when destType == typeof(CommentReport) => MapToCommentReport(s)!,

            // CommentLike
            CommentLike s when destType == typeof(GetCommentLikeDto) => MapToGetCommentLikeDto(s)!,
            CreateCommentLikeDto s when destType == typeof(CommentLike) => MapToCommentLike(s)!,
            UpdateCommentLikeDto s when destType == typeof(CommentLike) => MapToCommentLike(s)!,

            // Resource
            Resource s when destType == typeof(GetResourceDto) => MapToGetResourceDto(s)!,
            CreateResourceDto s when destType == typeof(Resource) => MapToResource(s)!,
            UpdateResourceDto s when destType == typeof(Resource) => MapToResource(s)!,

            // Review
            Review s when destType == typeof(GetReviewDto) => MapToGetReviewDto(s)!,
            CreateReviewDto s when destType == typeof(Review) => MapToReview(s)!,
            UpdateReviewDto s when destType == typeof(Review) => MapToReview(s)!,

            // ReviewLike
            ReviewLike s when destType == typeof(GetReviewLikeDto) => MapToGetReviewLikeDto(s)!,
            CreateReviewLikeDto s when destType == typeof(ReviewLike) => MapToReviewLike(s)!,
            UpdateReviewLikeDto s when destType == typeof(ReviewLike) => MapToReviewLike(s)!,

            // UserRecommendation
            UserRecommendation s when destType == typeof(GetUserRecommendationDto) => MapToGetUserRecommendationDto(s)!,
            CreateUserRecommendationDto s when destType == typeof(UserRecommendation) => MapToUserRecommendation(s)!,
            UpdateUserRecommendationDto s when destType == typeof(UserRecommendation) => MapToUserRecommendation(s)!,

            // UserWatchHistory
            UserWatchHistory s when destType == typeof(GetUserWatchHistoryDto) => MapToGetUserWatchHistoryDto(s)!,
            CreateUserWatchHistoryDto s when destType == typeof(UserWatchHistory) => MapToUserWatchHistory(s)!,
            UpdateUserWatchHistoryDto s when destType == typeof(UserWatchHistory) => MapToUserWatchHistory(s)!,

            // Notification
            Notification s when destType == typeof(GetNotificationDto) => MapToGetNotificationDto(s)!,
            CreateNotificationDto s when destType == typeof(Notification) => MapToNotification(s)!,
            UpdateNotificationDto s when destType == typeof(Notification) => MapToNotification(s)!,

            // SearchHistory
            SearchHistory s when destType == typeof(GetSearchHistoryDto) => MapToGetSearchHistoryDto(s)!,
            CreateSearchHistoryDto s when destType == typeof(SearchHistory) => MapToSearchHistory(s)!,
            UpdateSearchHistoryDto s when destType == typeof(SearchHistory) => MapToSearchHistory(s)!,

            // Character
            Character s when destType == typeof(GetCharacterDto) => MapToGetCharacterDto(s)!,
            Character s when destType == typeof(GetLightCharacterDto) => MapToGetLightCharacterDto(s)!,
            CreateCharacterDto s when destType == typeof(Character) => MapToCharacter(s)!,
            UpdateCharacterDto s when destType == typeof(Character) => MapToCharacter(s)!,

            _ => throw new NotSupportedException(
                $"Mapping from {source.GetType().FullName} to {destType.FullName} is not configured.")
        };
    }

    // Shared
    public FilterPagination MapToFilterPagination(FilterPaginationDto source) =>
        new(source.PageNumber, source.PageSize)
        {
            Filters = source.Filters.Select(group => group.Select(MapToFilter).ToList()).ToList(),
            Sorts = source.Sorts.Select(MapToSort).ToList()
        };

    public Filter MapToFilter(FilterDto source) =>
        new(source.SearchTerm, source.Column, source.FilterType, source.Negate);

    public Sort MapToSort(SortDto source) =>
        new(source.Column, source.SortOrder);

    // User
    [MapProperty(nameof(User.AvatarPath), nameof(GetUserDto.AvatarUrl))]
    [MapProperty(nameof(User.BackdropPath), nameof(GetUserDto.BackdropUrl))]
    public partial GetUserDto? MapToGetUserDto(User? source);

    [MapProperty(nameof(User.AvatarPath), nameof(GetPublicUserDto.AvatarUrl))]
    [MapProperty(nameof(User.BackdropPath), nameof(GetPublicUserDto.BackdropUrl))]
    public partial GetPublicUserDto? MapToGetPublicUserDto(User? source);

    public partial UpdateUserDto? MapToUpdateUserDto(User? source);
    public partial User? MapToUser(UpdateUserDto? source);

    // SeoAddition
    public partial GetSeoAdditionDto? MapToGetSeoAdditionDto(SeoAddition? source);
    public partial SeoAddition? MapToSeoAddition(CreateSeoAdditionDto? source);
    public partial SeoAddition? MapToSeoAddition(UpdateSeoAdditionDto? source);

    // Status
    public partial GetStatusDto? MapToGetStatusDto(Status? source);
    public partial Status? MapToStatus(CreateStatusDto? source);
    public partial Status? MapToStatus(UpdateStatusDto? source);

    // Source
    public partial GetSourceDto? MapToGetSourceDto(Source? source);
    public partial Source? MapToSource(CreateSourceDto? source);
    public partial Source? MapToSource(UpdateSourceDto? source);

    // RestrictedRating
    public partial GetRestrictedRatingDto? MapToGetRestrictedRatingDto(RestrictedRating? source);
    public partial RestrictedRating? MapToRestrictedRating(CreateRestrictedRatingDto? source);
    public partial RestrictedRating? MapToRestrictedRating(UpdateRestrictedRatingDto? source);

    // Period
    public partial GetPeriodDto? MapToGetPeriodDto(Period? source);
    public partial Period? MapToPeriod(CreatePeriodDto? source);
    public partial Period? MapToPeriod(UpdatePeriodDto? source);

    // Kind
    public partial GetKindDto? MapToGetKindDto(Kind? source);
    public partial Kind? MapToKind(CreateKindDto? source);
    public partial Kind? MapToKind(UpdateKindDto? source);

    // Format
    public partial GetFormatDto? MapToGetFormatDto(Format? source);
    public partial Format? MapToFormat(CreateFormatDto? source);
    public partial Format? MapToFormat(UpdateFormatDto? source);

    // Tag
    [MapProperty(nameof(Tag.ParentTag), nameof(GetTagDto.ParentTagId), Use = nameof(MapNullableTagId))]
    public partial GetTagDto? MapToGetTagDto(Tag? source);
    public partial Tag? MapToTag(CreateTagDto? source);
    public partial Tag? MapToTag(UpdateTagDto? source);

    // Country
    public partial GetCountryDto? MapToGetCountryDto(Country? source);
    public partial Country? MapToCountry(CreateCountryDto? source);
    public partial Country? MapToCountry(UpdateCountryDto? source);

    // Studio
    public partial GetStudioDto? MapToGetStudioDto(Studio? source);
    public partial Studio? MapToStudio(CreateStudioDto? source);
    public partial Studio? MapToStudio(UpdateStudioDto? source);

    // Dub
    public partial GetDubDto? MapToGetDubDto(Dub? source);
    public partial Dub? MapToDub(CreateDubDto? source);
    public partial Dub? MapToDub(UpdateDubDto? source);

    // Mediaplayer
    public partial GetMediaplayerDto? MapToGetMediaplayerDto(Mediaplayer? source);
    public partial Mediaplayer? MapToMediaplayer(CreateMediaplayerDto? source);
    public partial Mediaplayer? MapToMediaplayer(UpdateMediaplayerDto? source);

    // Anime
    [MapProperty(nameof(Anime.PosterPath), nameof(GetLightAnimeDto.PosterPathUrl))]
    public partial GetLightAnimeDto? MapToGetLightAnimeDto(Anime? source);

    [MapProperty(nameof(Anime.PosterPath), nameof(GetAnimeDto.PosterPathUrl))]
    [MapProperty(nameof(Anime.SimilarChildAnimes), nameof(GetAnimeDto.SimilarAnimes))]
    public partial GetAnimeDto? MapToGetAnimeDto(Anime? source);

    [MapperIgnoreTarget(nameof(Anime.Tags))]
    [MapperIgnoreTarget(nameof(Anime.Dubs))]
    [MapperIgnoreTarget(nameof(Anime.Countries))]
    [MapperIgnoreTarget(nameof(Anime.SimilarChildAnimes))]
    [MapperIgnoreTarget(nameof(Anime.Characters))]
    public partial Anime? MapToAnime(CreateAnimeDto? source);

    [MapperIgnoreTarget(nameof(Anime.Tags))]
    [MapperIgnoreTarget(nameof(Anime.Dubs))]
    [MapperIgnoreTarget(nameof(Anime.Countries))]
    [MapperIgnoreTarget(nameof(Anime.SimilarChildAnimes))]
    [MapperIgnoreTarget(nameof(Anime.Characters))]
    public partial Anime? MapToAnime(UpdateAnimeDto? source);

    // AnimeBackdrop
    [MapProperty(nameof(AnimeBackdrop.Anime), nameof(GetAnimeBackdropDto.AnimeId), Use = nameof(MapAnimeId))]
    [MapProperty(nameof(AnimeBackdrop.Path), nameof(GetAnimeBackdropDto.ImageUrl))]
    public partial GetAnimeBackdropDto? MapToGetAnimeBackdropDto(AnimeBackdrop? source);
    public AnimeBackdrop MapToAnimeBackdrop(CreateAnimeBackdropDto source) => CreateInstance<AnimeBackdrop>();
    public partial AnimeBackdrop? MapToAnimeBackdrop(UpdateAnimeBackdropDto? source);

    // AnimeVideoKind
    public partial GetAnimeVideoKindDto? MapToGetAnimeVideoKindDto(AnimeVideoKind? source);
    public partial AnimeVideoKind? MapToAnimeVideoKind(CreateAnimeVideoKindDto? source);
    public partial AnimeVideoKind? MapToAnimeVideoKind(UpdateAnimeVideoKindDto? source);

    // AnimeVideo
    [MapProperty(nameof(AnimeVideo.AnimeVideoKind), nameof(GetAnimeVideoDto.AnimeVideoKindId), Use = nameof(MapAnimeVideoKindId))]
    public partial GetAnimeVideoDto? MapToGetAnimeVideoDto(AnimeVideo? source);
    public partial AnimeVideo? MapToAnimeVideo(CreateAnimeVideoDto? source);
    public partial AnimeVideo? MapToAnimeVideo(UpdateAnimeVideoDto? source);

    // AlternativeName
    [MapProperty(nameof(AlternativeName.Anime), nameof(GetAlternativeNameDto.AnimeId), Use = nameof(MapAnimeId))]
    public partial GetAlternativeNameDto? MapToGetAlternativeNameDto(AlternativeName? source);
    public partial AlternativeName? MapToAlternativeName(CreateAlternativeNameDto? source);
    public partial AlternativeName? MapToAlternativeName(UpdateAlternativeNameDto? source);

    // ExternalLink
    [MapProperty(nameof(ExternalLink.Anime), nameof(GetExternalLinkDto.AnimeId), Use = nameof(MapAnimeId))]
    public partial GetExternalLinkDto? MapToGetExternalLinkDto(ExternalLink? source);
    public partial ExternalLink? MapToExternalLink(CreateExternalLinkDto? source);
    public partial ExternalLink? MapToExternalLink(UpdateExternalLinkDto? source);

    // RelatedType
    public partial GetRelatedTypeDto? MapToGetRelatedTypeDto(RelatedType? source);
    public partial RelatedType? MapToRelatedType(CreateRelatedTypeDto? source);
    public partial RelatedType? MapToRelatedType(UpdateRelatedTypeDto? source);

    // AnimeGroup
    public partial GetAnimeGroupDto? MapToGetAnimeGroupDto(AnimeGroup? source);
    public partial AnimeGroup? MapToAnimeGroup(CreateAnimeGroupDto? source);
    public partial AnimeGroup? MapToAnimeGroup(UpdateAnimeGroupDto? source);

    // Related
    [MapProperty(nameof(Related.FirstId), nameof(GetRelatedDto.AnimeId))]
    [MapProperty(nameof(Related.SecondId), nameof(GetRelatedDto.AnimeGroupId))]
    [MapProperty(nameof(Related.RelatedType), nameof(GetRelatedDto.RelatedTypeId), Use = nameof(MapRelatedTypeId))]
    public partial GetRelatedDto? MapToGetRelatedDto(Related? source);

    [MapProperty(nameof(CreateRelatedDto.AnimeId), nameof(Related.FirstId))]
    [MapProperty(nameof(CreateRelatedDto.AnimeGroupId), nameof(Related.SecondId))]
    public partial Related? MapToRelated(CreateRelatedDto? source);

    [MapProperty(nameof(UpdateRelatedDto.AnimeId), nameof(Related.FirstId))]
    [MapProperty(nameof(UpdateRelatedDto.AnimeGroupId), nameof(Related.SecondId))]
    public partial Related? MapToRelated(UpdateRelatedDto? source);

    // Season
    [MapProperty(nameof(Season.First), nameof(GetSeasonDto.Anime))]
    [MapProperty(nameof(Season.Second), nameof(GetSeasonDto.AnimeGroup))]
    public partial GetSeasonDto? MapToGetSeasonDto(Season? source);

    [MapProperty(nameof(CreateSeasonDto.AnimeId), nameof(Season.FirstId))]
    [MapProperty(nameof(CreateSeasonDto.AnimeGroupId), nameof(Season.SecondId))]
    public partial Season? MapToSeason(CreateSeasonDto? source);

    [MapProperty(nameof(UpdateSeasonDto.AnimeId), nameof(Season.FirstId))]
    [MapProperty(nameof(UpdateSeasonDto.AnimeGroupId), nameof(Season.SecondId))]
    public partial Season? MapToSeason(UpdateSeasonDto? source);

    // Episode
    public partial GetEpisodeDto? MapToGetEpisodeDto(Episode? source);
    public partial Episode? MapToEpisode(CreateEpisodeDto? source);
    public partial Episode? MapToEpisode(UpdateEpisodeDto? source);

    // EpisodeImage
    [MapProperty(nameof(EpisodeImage.Episode), nameof(GetEpisodeImageDto.EpisodeId), Use = nameof(MapEpisodeId))]
    [MapProperty(nameof(EpisodeImage.Path), nameof(GetEpisodeImageDto.ImageUrl))]
    public partial GetEpisodeImageDto? MapToGetEpisodeImageDto(EpisodeImage? source);
    public EpisodeImage MapToEpisodeImage(CreateEpisodeImageDto source) => CreateInstance<EpisodeImage>();
    public partial EpisodeImage? MapToEpisodeImage(UpdateEpisodeImageDto? source);

    // Collection
    public partial GetCollectionDto? MapToGetCollectionDto(Collection? source);
    public partial Collection? MapToCollection(CreateCollectionDto? source);
    public partial Collection? MapToCollection(UpdateCollectionDto? source);

    // Language
    public partial GetLanguageDto? MapToGetLanguageDto(Language? source);
    public partial Language? MapToLanguage(CreateLanguageDto? source);
    public partial Language? MapToLanguage(UpdateLanguageDto? source);

    // Comment
    [MapProperty(nameof(Comment.Parent), nameof(GetCommentDto.ParentId), Use = nameof(MapCommentableId))]
    public partial GetCommentDto? MapToGetCommentDto(Comment? source);
    public partial Comment? MapToComment(CreateCommentDto? source);
    public partial Comment? MapToComment(UpdateCommentDto? source);

    // LanguageMediaplayer
    public partial GetLanguageMediaplayerDto? MapToGetLanguageMediaplayerDto(LanguageMediaplayer? source);
    public partial LanguageMediaplayer? MapToLanguageMediaplayer(CreateLanguageMediaplayerDto? source);
    public partial LanguageMediaplayer? MapToLanguageMediaplayer(UpdateLanguageMediaplayerDto? source);

    // Provider
    public partial GetProviderDto? MapToGetProviderDto(Provider? source);
    public partial Provider? MapToProvider(CreateProviderDto? source);
    public partial Provider? MapToProvider(UpdateProviderDto? source);

    // UserSetting
    public partial GetUserSettingDto? MapToGetUserSettingDto(UserSetting? source);
    public partial UserSetting? MapToUserSetting(CreateUserSettingDto? source);
    public partial UserSetting? MapToUserSetting(UpdateUserSettingDto? source);

    // EmojiGroup
    public partial GetEmojiGroupDto? MapToGetEmojiGroupDto(EmojiGroup? source);
    public partial EmojiGroup? MapToEmojiGroup(CreateEmojiGroupDto? source);
    public partial EmojiGroup? MapToEmojiGroup(UpdateEmojiGroupDto? source);

    // UserAnimeListType
    public partial GetUserAnimeListTypeDto? MapToGetUserAnimeListTypeDto(UserAnimeListType? source);
    public partial UserAnimeListType? MapToUserAnimeListType(CreateUserAnimeListTypeDto? source);
    public partial UserAnimeListType? MapToUserAnimeListType(UpdateUserAnimeListTypeDto? source);

    // UserAnimeList
    [MapProperty(nameof(UserAnimeList.First), nameof(GetUserAnimeListDto.User))]
    [MapProperty(nameof(UserAnimeList.Second), nameof(GetUserAnimeListDto.Anime))]
    public partial GetUserAnimeListDto? MapToGetUserAnimeListDto(UserAnimeList? source);

    [MapProperty(nameof(CreateUserAnimeListDto.UserId), nameof(UserAnimeList.FirstId))]
    [MapProperty(nameof(CreateUserAnimeListDto.AnimeId), nameof(UserAnimeList.SecondId))]
    public partial UserAnimeList? MapToUserAnimeList(CreateUserAnimeListDto? source);

    [MapProperty(nameof(UpdateUserAnimeListDto.UserId), nameof(UserAnimeList.FirstId))]
    [MapProperty(nameof(UpdateUserAnimeListDto.AnimeId), nameof(UserAnimeList.SecondId))]
    public partial UserAnimeList? MapToUserAnimeList(UpdateUserAnimeListDto? source);

    // AnimeRating
    [MapProperty(nameof(AnimeRating.FirstId), nameof(GetAnimeRatingDto.UserId))]
    [MapProperty(nameof(AnimeRating.SecondId), nameof(GetAnimeRatingDto.AnimeId))]
    public partial GetAnimeRatingDto? MapToGetAnimeRatingDto(AnimeRating? source);

    [MapProperty(nameof(CreateAnimeRatingDto.UserId), nameof(AnimeRating.FirstId))]
    [MapProperty(nameof(CreateAnimeRatingDto.AnimeId), nameof(AnimeRating.SecondId))]
    public partial AnimeRating? MapToAnimeRating(CreateAnimeRatingDto? source);

    [MapProperty(nameof(UpdateAnimeRatingDto.UserId), nameof(AnimeRating.FirstId))]
    [MapProperty(nameof(UpdateAnimeRatingDto.AnimeId), nameof(AnimeRating.SecondId))]
    public partial AnimeRating? MapToAnimeRating(UpdateAnimeRatingDto? source);

    // CommentReportType
    public partial GetCommentReportTypeDto? MapToGetCommentReportTypeDto(CommentReportType? source);
    public partial CommentReportType? MapToCommentReportType(CreateCommentReportTypeDto? source);
    public partial CommentReportType? MapToCommentReportType(UpdateCommentReportTypeDto? source);

    // CommentReport
    public partial GetCommentReportDto? MapToGetCommentReportDto(CommentReport? source);
    public partial CommentReport? MapToCommentReport(CreateCommentReportDto? source);
    public partial CommentReport? MapToCommentReport(UpdateCommentReportDto? source);

    // CommentLike
    [MapProperty(nameof(CommentLike.Comment), nameof(GetCommentLikeDto.CommentId), Use = nameof(MapCommentId))]
    [MapProperty(nameof(CommentLike.User), nameof(GetCommentLikeDto.UserId), Use = nameof(MapUserId))]
    public partial GetCommentLikeDto? MapToGetCommentLikeDto(CommentLike? source);
    public partial CommentLike? MapToCommentLike(CreateCommentLikeDto? source);
    public partial CommentLike? MapToCommentLike(UpdateCommentLikeDto? source);

    // Resource
    public partial GetResourceDto? MapToGetResourceDto(Resource? source);
    public partial Resource? MapToResource(CreateResourceDto? source);
    public partial Resource? MapToResource(UpdateResourceDto? source);

    // Review
    public partial GetReviewDto? MapToGetReviewDto(Review? source);
    public partial Review? MapToReview(CreateReviewDto? source);
    public partial Review? MapToReview(UpdateReviewDto? source);

    // ReviewLike
    public partial GetReviewLikeDto? MapToGetReviewLikeDto(ReviewLike? source);
    public partial ReviewLike? MapToReviewLike(CreateReviewLikeDto? source);
    public partial ReviewLike? MapToReviewLike(UpdateReviewLikeDto? source);

    // UserRecommendation
    public partial GetUserRecommendationDto? MapToGetUserRecommendationDto(UserRecommendation? source);
    public partial UserRecommendation? MapToUserRecommendation(CreateUserRecommendationDto? source);
    public partial UserRecommendation? MapToUserRecommendation(UpdateUserRecommendationDto? source);

    // UserWatchHistory
    [MapProperty(nameof(UserWatchHistory.First), nameof(GetUserWatchHistoryDto.User))]
    [MapProperty(nameof(UserWatchHistory.Second), nameof(GetUserWatchHistoryDto.Episode))]
    public partial GetUserWatchHistoryDto? MapToGetUserWatchHistoryDto(UserWatchHistory? source);

    [MapProperty(nameof(CreateUserWatchHistoryDto.UserId), nameof(UserWatchHistory.FirstId))]
    [MapProperty(nameof(CreateUserWatchHistoryDto.EpisodeId), nameof(UserWatchHistory.SecondId))]
    public partial UserWatchHistory? MapToUserWatchHistory(CreateUserWatchHistoryDto? source);

    [MapProperty(nameof(UpdateUserWatchHistoryDto.UserId), nameof(UserWatchHistory.FirstId))]
    [MapProperty(nameof(UpdateUserWatchHistoryDto.EpisodeId), nameof(UserWatchHistory.SecondId))]
    public partial UserWatchHistory? MapToUserWatchHistory(UpdateUserWatchHistoryDto? source);

    // Notification
    [MapProperty(nameof(Notification.FirstId), nameof(GetNotificationDto.UserId))]
    [MapProperty(nameof(Notification.SecondId), nameof(GetNotificationDto.AnimeId))]
    [MapProperty(nameof(Notification.Resource), nameof(GetNotificationDto.ResourceId), Use = nameof(MapResourceId))]
    public partial GetNotificationDto? MapToGetNotificationDto(Notification? source);

    [MapProperty(nameof(CreateNotificationDto.UserId), nameof(Notification.FirstId))]
    [MapProperty(nameof(CreateNotificationDto.AnimeId), nameof(Notification.SecondId))]
    public partial Notification? MapToNotification(CreateNotificationDto? source);

    [MapProperty(nameof(UpdateNotificationDto.UserId), nameof(Notification.FirstId))]
    [MapProperty(nameof(UpdateNotificationDto.AnimeId), nameof(Notification.SecondId))]
    public partial Notification? MapToNotification(UpdateNotificationDto? source);

    // SearchHistory
    public partial GetSearchHistoryDto? MapToGetSearchHistoryDto(SearchHistory? source);
    public partial SearchHistory? MapToSearchHistory(CreateSearchHistoryDto? source);
    public partial SearchHistory? MapToSearchHistory(UpdateSearchHistoryDto? source);

    // Character
    [MapProperty(nameof(Character.ImagePath), nameof(GetCharacterDto.ImageUrl))]
    public partial GetCharacterDto? MapToGetCharacterDto(Character? source);

    [MapProperty(nameof(Character.ImagePath), nameof(GetLightCharacterDto.ImageUrl))]
    public partial GetLightCharacterDto? MapToGetLightCharacterDto(Character? source);

    [MapperIgnoreTarget(nameof(Character.Animes))]
    [MapperIgnoreTarget(nameof(Character.Tags))]
    public partial Character? MapToCharacter(CreateCharacterDto? source);

    [MapperIgnoreTarget(nameof(Character.Animes))]
    [MapperIgnoreTarget(nameof(Character.Tags))]
    public partial Character? MapToCharacter(UpdateCharacterDto? source);
}
