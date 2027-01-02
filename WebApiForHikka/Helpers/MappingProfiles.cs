using AutoMapper;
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
using WebApiForHikka.Dtos.Shared;

namespace WebApiForHikka.WebApi.Helpers;

public class MappingProfiles : Profile
{
    public MappingProfiles()
    {
        //Shared
        CreateMap<FilterPaginationDto, FilterPagination>().ForMember(
            c => c.Filters,
            op => op.MapFrom(v => v.Filters)).ForMember(
            c => c.Sorts,
            op => op.MapFrom(v => v.Sorts));

        CreateMap<FilterDto, Filter>();

        CreateMap<SortDto, Sort>();

        //User
        CreateMap<User, GetUserDto>().ForMember(
            c => c.UserSetting,
            op => op.MapFrom(v => v.UserSetting)).ForMember(
            c => c.AvatarUrl,
            op => op.MapFrom(v => v.AvatarPath)).ForMember(
            c => c.BackdropUrl,
            op => op.MapFrom(v => v.BackdropPath));

        CreateMap<User, GetPublicUserDto>().ForMember(
            dest => dest.AvatarUrl,
            opt => opt.MapFrom(src => src.AvatarPath)).ForMember(
            dest => dest.BackdropUrl,
            opt => opt.MapFrom(src => src.BackdropPath));

        CreateMap<User, UpdateUserDto>();

        CreateMap<UpdateUserDto, User>();

        //SeoAddition
        CreateMap<SeoAddition, GetSeoAdditionDto>();

        CreateMap<CreateSeoAdditionDto, SeoAddition>();

        CreateMap<UpdateSeoAdditionDto, SeoAddition>();

        CreateMap<CreateDtoWithSeoAddition, ModelWithSeoAddition>().ForMember(
            c => c.SeoAddition,
            op => op.MapFrom(v => v.SeoAddition));

        CreateMap<UpdateDtoWithSeoAddition, ModelWithSeoAddition>().ForMember(
            c => c.SeoAddition,
            op => op.MapFrom(v => v.SeoAddition));

        //Status

        CreateMap<Status, GetStatusDto>();

        CreateMap<CreateStatusDto, Status>();

        CreateMap<UpdateStatusDto, Status>();

        //Source

        CreateMap<Source, GetSourceDto>();

        CreateMap<CreateSourceDto, Source>();

        CreateMap<UpdateSourceDto, Source>();

        //RestrictedRating

        CreateMap<RestrictedRating, GetRestrictedRatingDto>();

        CreateMap<CreateRestrictedRatingDto, RestrictedRating>();

        CreateMap<UpdateRestrictedRatingDto, RestrictedRating>();

        //Period

        CreateMap<Period, GetPeriodDto>();

        CreateMap<CreatePeriodDto, Period>();

        CreateMap<UpdatePeriodDto, Period>();

        //Kind

        CreateMap<Kind, GetKindDto>();

        CreateMap<CreateKindDto, Kind>();

        CreateMap<UpdateKindDto, Kind>();

        //Format

        CreateMap<Format, GetFormatDto>();

        CreateMap<CreateFormatDto, Format>();

        CreateMap<UpdateFormatDto, Format>();

        //Tag

        CreateMap<Tag, GetTagDto>().ForMember(
            c => c.ParentTagId,
            op => op.MapFrom(v => v.ParentTag!.Id));

        CreateMap<CreateTagDto, Tag>();

        CreateMap<UpdateTagDto, Tag>();

        //Country

        CreateMap<Country, GetCountryDto>();

        CreateMap<CreateCountryDto, Country>();

        CreateMap<UpdateCountryDto, Country>();

        //Studio

        CreateMap<Studio, GetStudioDto>();

        CreateMap<CreateStudioDto, Studio>();

        CreateMap<UpdateStudioDto, Studio>();

        //Dub

        CreateMap<Dub, GetDubDto>();

        CreateMap<CreateDubDto, Dub>();

        CreateMap<UpdateDubDto, Dub>();


        //Mediaplayer

        CreateMap<Mediaplayer, GetMediaplayerDto>();

        CreateMap<CreateMediaplayerDto, Mediaplayer>();

        CreateMap<UpdateMediaplayerDto, Mediaplayer>();


        //Anime

        CreateMap<Anime, GetLightAnimeDto>().ForMember(
            c => c.Kind,
            op => op.MapFrom(v => v.Kind)).ForMember(
            c => c.Status,
            op => op.MapFrom(v => v.Status)).ForMember(
            c => c.Period,
            op => op.MapFrom(v => v.Period)).ForMember(
            c => c.RestrictedRating,
            op => op.MapFrom(v => v.RestrictedRating)).ForMember(
            c => c.PosterPathUrl,
op => op.MapFrom(v => v.PosterPath)
            );


        CreateMap<Anime, GetAnimeDto>().ForMember(
            c => c.Kind,
            op => op.MapFrom(v => v.Kind)).ForMember(
            c => c.Status,
            op => op.MapFrom(v => v.Status)).ForMember(
            c => c.Period,
            op => op.MapFrom(v => v.Period)).ForMember(
            c => c.RestrictedRating,
            op => op.MapFrom(v => v.RestrictedRating)).ForMember(
            c => c.Source,
            op => op.MapFrom(v => v.Source)).ForMember(
            c => c.PosterPathUrl,
            op => op.MapFrom(v => v.PosterPath)).ForMember(
            c => c.Tags,
            op => op.MapFrom(v => v.Tags)).ForMember(
            c => c.Dubs,
            op => op.MapFrom(v => v.Dubs)).ForMember(
            c => c.Countries,
            op => op.MapFrom(v => v.Countries)).ForMember(
            c => c.RelatedAnimeGroups,
            op => op.MapFrom(v => v.RelatedAnimeGroups)).ForMember(
            c => c.SeasonAnimeGroups,
            op => op.MapFrom(v => v.SeasonAnimeGroups)).ForMember(
            c => c.SimilarAnimes,
            op => op.MapFrom(v => v.SimilarChildAnimes)).ForMember(
            c => c.Characters,
            op => op.MapFrom(v => v.Characters));

        CreateMap<CreateAnimeDto, Anime>().ForMember(
            c => c.Tags,
            op => op.Ignore()).ForMember(
            c => c.Dubs,
            op => op.Ignore()).ForMember(
            c => c.Countries,
            op => op.Ignore()).ForMember(
            c => c.SimilarChildAnimes,
            op => op.Ignore()).ForMember(
            c => c.Characters,
            op => op.Ignore());

        CreateMap<UpdateAnimeDto, Anime>().ForMember(
            c => c.Tags,
            op => op.Ignore()).ForMember(
            c => c.Dubs,
            op => op.Ignore()).ForMember(
            c => c.Countries,
            op => op.Ignore()).ForMember(
            c => c.SimilarChildAnimes,
            op => op.Ignore()).ForMember(
            c => c.Characters,
            op => op.Ignore());


        //AnimeBackdrop

        CreateMap<AnimeBackdrop, GetAnimeBackdropDto>().ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.Anime.Id)).ForMember(
            c => c.ImageUrl,
            op => op.MapFrom(v => v.Path)
        );

        CreateMap<CreateAnimeBackdropDto, AnimeBackdrop>();

        CreateMap<UpdateAnimeBackdropDto, AnimeBackdrop>();

        //AnimeVideoKind

        CreateMap<AnimeVideoKind, GetAnimeVideoKindDto>();

        CreateMap<CreateAnimeVideoKindDto, AnimeVideoKind>();

        CreateMap<UpdateAnimeVideoKindDto, AnimeVideoKind>();

        //AnimeVideo

        CreateMap<AnimeVideo, GetAnimeVideoDto>().ForMember(
            c => c.AnimeVideoKindId,
            op => op.MapFrom(v => v.AnimeVideoKind.Id));

        CreateMap<CreateAnimeVideoDto, AnimeVideo>();

        CreateMap<UpdateAnimeVideoDto, AnimeVideo>();

        //AlternativeName

        CreateMap<AlternativeName, GetAlternativeNameDto>().ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.Anime.Id));

        CreateMap<CreateAlternativeNameDto, AlternativeName>();

        CreateMap<UpdateAlternativeNameDto, AlternativeName>();

        //ExternalLink

        CreateMap<ExternalLink, GetExternalLinkDto>().ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.Anime.Id));

        CreateMap<CreateExternalLinkDto, ExternalLink>();

        CreateMap<UpdateExternalLinkDto, ExternalLink>();

        //RelatedType

        CreateMap<RelatedType, GetRelatedTypeDto>();

        CreateMap<CreateRelatedTypeDto, RelatedType>();

        CreateMap<UpdateRelatedTypeDto, RelatedType>();

        //AnimeGroup

        CreateMap<AnimeGroup, GetAnimeGroupDto>();

        CreateMap<CreateAnimeGroupDto, AnimeGroup>();

        CreateMap<UpdateAnimeGroupDto, AnimeGroup>();

        //Related

        CreateMap<Related, GetRelatedDto>().ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.FirstId)).ForMember(
            c => c.AnimeGroupId,
            op => op.MapFrom(v => v.SecondId)).ForMember(
            c => c.RelatedTypeId,
            op => op.MapFrom(v => v.RelatedType.Id));

        CreateMap<CreateRelatedDto, Related>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.AnimeId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeGroupId));

        CreateMap<UpdateRelatedDto, Related>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.AnimeId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeGroupId));

        //Season

        CreateMap<Season, GetSeasonDto>().ForMember(
            c => c.Anime,
            op => op.MapFrom(v => v.First)).ForMember(
            c => c.AnimeGroup,
            op => op.MapFrom(v => v.Second));

        CreateMap<CreateSeasonDto, Season>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.AnimeId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeGroupId));

        CreateMap<UpdateSeasonDto, Season>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.AnimeId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeGroupId));

        //Episode

        CreateMap<Episode, GetEpisodeDto>();

        CreateMap<CreateEpisodeDto, Episode>();

        CreateMap<UpdateEpisodeDto, Episode>();

        //EpisodeImage

        CreateMap<EpisodeImage, GetEpisodeImageDto>().ForMember(
            c => c.ImageUrl,
            op => op.MapFrom(v => v.Path));

        CreateMap<CreateEpisodeImageDto, EpisodeImage>();

        CreateMap<UpdateEpisodeImageDto, EpisodeImage>();


        //Collection

        CreateMap<Collection, GetCollectionDto>();

        CreateMap<CreateCollectionDto, Collection>();

        CreateMap<UpdateCollectionDto, Collection>();

        // Language

        CreateMap<Language, GetLanguageDto>();

        CreateMap<CreateLanguageDto, Language>();

        CreateMap<UpdateLanguageDto, Language>();

        //Comment

        CreateMap<Comment, GetCommentDto>().ForMember(
            c => c.User,
            op => op.MapFrom(v => v.User)).ForMember(
            c => c.ParentId,
            op => op.MapFrom(v => v.Parent.Id));

        CreateMap<CreateCommentDto, Comment>();

        CreateMap<UpdateCommentDto, Comment>();

        // LanguageMediaplayer

        CreateMap<LanguageMediaplayer, GetLanguageMediaplayerDto>();

        CreateMap<CreateLanguageMediaplayerDto, LanguageMediaplayer>();

        CreateMap<UpdateLanguageMediaplayerDto, LanguageMediaplayer>();

        // Provider

        CreateMap<Provider, GetProviderDto>();

        CreateMap<CreateProviderDto, Provider>();

        CreateMap<UpdateProviderDto, Provider>();

        // UserSetting
        CreateMap<UserSetting, GetUserSettingDto>();

        CreateMap<CreateUserSettingDto, UserSetting>();

        CreateMap<UpdateUserSettingDto, UserSetting>();

        // EmojiGroup

        CreateMap<EmojiGroup, GetEmojiGroupDto>();

        CreateMap<CreateEmojiGroupDto, EmojiGroup>();

        CreateMap<UpdateEmojiGroupDto, EmojiGroup>();

        // UserAnimeListType

        CreateMap<UserAnimeListType, GetUserAnimeListTypeDto>();

        CreateMap<CreateUserAnimeListTypeDto, UserAnimeListType>();

        CreateMap<UpdateUserAnimeListTypeDto, UserAnimeListType>();

        // UserAnimeList
        CreateMap<UserAnimeList, GetUserAnimeListDto>().ForMember(
            c => c.UserAnimeListType,
            op => op.MapFrom(v => v.UserAnimeListType)).ForMember(
            c => c.User,
            op => op.MapFrom(v => v.First)).ForMember(
            c => c.Anime,
            op => op.MapFrom(v => v.Second));

        CreateMap<CreateUserAnimeListDto, UserAnimeList>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));

        CreateMap<UpdateUserAnimeListDto, UserAnimeList>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));

        // AnimeRating

        CreateMap<AnimeRating, GetAnimeRatingDto>().ForMember(
            c => c.UserId,
            op => op.MapFrom(v => v.FirstId)).ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.SecondId));

        CreateMap<CreateAnimeRatingDto, AnimeRating>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));


        CreateMap<UpdateAnimeRatingDto, AnimeRating>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));

        // CommentReportType

        CreateMap<CommentReportType, GetCommentReportTypeDto>();

        CreateMap<CreateCommentReportTypeDto, CommentReportType>();

        CreateMap<UpdateCommentReportTypeDto, CommentReportType>();

        // CommentReport

        CreateMap<CommentReport, GetCommentReportDto>().ForMember(
            c => c.Comment,
            op => op.MapFrom(v => v.Comment)).ForMember(
            c => c.User,
            op => op.MapFrom(v => v.User)).ForMember(
            c => c.CommentReportType,
            op => op.MapFrom(v => v.CommentReportType));

        CreateMap<CreateCommentReportDto, CommentReport>();

        CreateMap<UpdateCommentReportDto, CommentReport>();

        // CommentLike

        CreateMap<CommentLike, GetCommentLikeDto>().ForMember(
            c => c.CommentId,
            op => op.MapFrom(v => v.Comment.Id)).ForMember(
            c => c.UserId,
            op => op.MapFrom(v => v.User.Id));

        CreateMap<CreateCommentLikeDto, CommentLike>();

        CreateMap<UpdateCommentLikeDto, CommentLike>();

        //Resource

        CreateMap<Resource, GetResourceDto>();

        CreateMap<CreateResourceDto, Resource>();

        CreateMap<UpdateResourceDto, Resource>();


        // Review

        CreateMap<Review, GetReviewDto>();

        CreateMap<CreateReviewDto, Review>();

        CreateMap<UpdateReviewDto, Review>();

        // ReviewLike

        CreateMap<ReviewLike, GetReviewLikeDto>();

        CreateMap<CreateReviewLikeDto, ReviewLike>();

        CreateMap<UpdateReviewLikeDto, ReviewLike>();

        // UserRecommendation

        CreateMap<UserRecommendation, GetUserRecommendationDto>();

        CreateMap<CreateUserRecommendationDto, UserRecommendation>();

        CreateMap<UpdateUserRecommendationDto, UserRecommendation>();

        //UserWatchHistory

        CreateMap<UserWatchHistory, GetUserWatchHistoryDto>().ForMember(
            c => c.User,
            op => op.MapFrom(v => v.First)).ForMember(
            c => c.Episode,
            op => op.MapFrom(v => v.Second));

        CreateMap<CreateUserWatchHistoryDto, UserWatchHistory>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.EpisodeId));

        CreateMap<UpdateUserWatchHistoryDto, UserWatchHistory>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.EpisodeId));

        //Notifications

        CreateMap<Notification, GetNotificationDto>().ForMember(
            c => c.UserId,
            op => op.MapFrom(v => v.FirstId)).ForMember(
            c => c.AnimeId,
            op => op.MapFrom(v => v.SecondId)).ForMember(
            c => c.ResourceId,
            op => op.MapFrom(v => v.Resource.Id));

        CreateMap<CreateNotificationDto, Notification>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));

        CreateMap<UpdateNotificationDto, Notification>().ForMember(
            c => c.FirstId,
            op => op.MapFrom(v => v.UserId)).ForMember(
            c => c.SecondId,
            op => op.MapFrom(v => v.AnimeId));


        //SearchHistories

        CreateMap<SearchHistory, GetSearchHistoryDto>();

        CreateMap<CreateSearchHistoryDto, SearchHistory>();

        CreateMap<UpdateSearchHistoryDto, SearchHistory>();

        //Characters

        CreateMap<Character, GetCharacterDto>().ForMember(
            c => c.ImageUrl,
            op => op.MapFrom(v => v.ImagePath)
            ).ForMember(
            c => c.Animes,
            op => op.MapFrom(v => v.Animes)
            );

        CreateMap<Character, GetLightCharacterDto>().ForMember(
            c => c.ImageUrl,
            op => op.MapFrom(v => v.ImagePath)
            );


        CreateMap<CreateCharacterDto, Character>().ForMember(
            c => c.Animes,
            op => op.Ignore()
            ).ForMember(
            c => c.Tags,
            op => op.Ignore()
            );

        CreateMap<UpdateCharacterDto, Character>().ForMember(
            c => c.Animes,
            op => op.Ignore()
            ).ForMember(
            c => c.Tags,
            op => op.Ignore()
            );

    }
}