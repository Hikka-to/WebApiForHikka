using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;

namespace WebApiForHikka.Test.Repository;

public class HikkaDbContextModelTest
{
    private static HikkaDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<HikkaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new HikkaDbContext(options);
    }

    [Fact]
    public void HikkaDbContext_CharacterTagsRelationship_UsesTagCharacterJoinEntity()
    {
        using var dbContext = CreateInMemoryDbContext();

        var characterEntity = dbContext.Model.FindEntityType(typeof(Character));
        var tagEntity = dbContext.Model.FindEntityType(typeof(Tag));
        var animeEntity = dbContext.Model.FindEntityType(typeof(Anime));
        var tagAnimeEntity = dbContext.Model.FindEntityType(typeof(TagAnime));

        characterEntity.Should().NotBeNull();
        tagEntity.Should().NotBeNull();
        animeEntity.Should().NotBeNull();
        tagAnimeEntity.Should().NotBeNull();

        var characterTagsSkipNav = characterEntity!.FindSkipNavigation(nameof(Character.Tags));
        var tagCharactersSkipNav = tagEntity!.FindSkipNavigation(nameof(Tag.Characters));
        var animeTagsSkipNav = animeEntity!.FindSkipNavigation(nameof(Anime.Tags));
        var tagAnimesSkipNav = tagEntity.FindSkipNavigation(nameof(Tag.Animes));

        characterTagsSkipNav.Should().NotBeNull();
        characterTagsSkipNav!.JoinEntityType.ClrType.Should().Be(typeof(TagCharacter));

        tagCharactersSkipNav.Should().NotBeNull();
        tagCharactersSkipNav!.JoinEntityType.ClrType.Should().Be(typeof(TagCharacter));

        animeTagsSkipNav.Should().NotBeNull();
        animeTagsSkipNav!.JoinEntityType.ClrType.Should().Be(typeof(TagAnime));

        tagAnimesSkipNav.Should().NotBeNull();
        tagAnimesSkipNav!.JoinEntityType.ClrType.Should().Be(typeof(TagAnime));

        tagAnimeEntity!.FindProperty("CharactersId").Should().BeNull();
        tagAnimeEntity.GetForeignKeys()
            .Should()
            .NotContain(fk => fk.PrincipalEntityType.ClrType == typeof(Character));
    }

    [Fact]
    public async Task HikkaDbContext_AssigningTagToCharacter_PersistsInTagCharactersNotTagAnimes()
    {
        await using var dbContext = CreateInMemoryDbContext();

        var tag = GetTagModels.GetModelSample();
        var character = GetCharacterModels.GetSample();
        character.Tags.Add(tag);

        dbContext.Characters.Add(character);
        await dbContext.SaveChangesAsync();

        var tagCharacters = await dbContext.TagCharacters.ToListAsync();
        var tagAnimes = await dbContext.TagAnimes.ToListAsync();

        tagCharacters.Should().ContainSingle(tc => tc.FirstId == tag.Id && tc.SecondId == character.Id);
        tagAnimes.Should().BeEmpty();
    }

    [Fact]
    public void HikkaDbContext_EpisodeAnimeId_HasForeignKeyToAnimeAndIndex()
    {
        using var dbContext = CreateInMemoryDbContext();

        var episodeEntity = dbContext.Model.FindEntityType(typeof(Episode));
        episodeEntity.Should().NotBeNull();

        var animeForeignKey = episodeEntity!.GetForeignKeys()
            .SingleOrDefault(fk =>
                fk.PrincipalEntityType.ClrType == typeof(Anime) &&
                fk.Properties.Select(p => p.Name).SequenceEqual([nameof(Episode.AnimeId)]));

        animeForeignKey.Should().NotBeNull();
        animeForeignKey!.DeleteBehavior.Should().Be(DeleteBehavior.Cascade);

        var animeIdIndex = episodeEntity.GetIndexes()
            .SingleOrDefault(idx =>
                idx.Properties.Select(p => p.Name).SequenceEqual([nameof(Episode.AnimeId)]));

        animeIdIndex.Should().NotBeNull();
    }

    [Fact]
    public void HikkaDbContext_LookupForeignKeys_UseDeleteBehaviorRestrict()
    {
        using var dbContext = CreateInMemoryDbContext();

        HashSet<Type> lookupEntityTypes =
        [
            typeof(Kind),
            typeof(Status),
            typeof(Period),
            typeof(Source),
            typeof(RestrictedRating),
            typeof(Format),
            typeof(Language),
            typeof(Mediaplayer),
            typeof(RelatedType),
            typeof(CommentReportType),
            typeof(UserAnimeListType),
            typeof(AnimeVideoKind),
            typeof(Provider),
            typeof(Resource)
        ];

        var lookupForeignKeys = dbContext.Model.GetEntityTypes()
            .SelectMany(e => e.GetForeignKeys())
            .Where(fk => lookupEntityTypes.Contains(fk.PrincipalEntityType.ClrType))
            .ToList();

        lookupForeignKeys.Should().NotBeEmpty();
        lookupForeignKeys.Should().OnlyContain(fk => fk.DeleteBehavior == DeleteBehavior.Restrict);

        var animeEntity = dbContext.Model.FindEntityType(typeof(Anime));
        animeEntity.Should().NotBeNull();

        Type[] animeLookupTargets =
        [
            typeof(Kind),
            typeof(Status),
            typeof(Period),
            typeof(Source),
            typeof(RestrictedRating)
        ];

        foreach (var targetType in animeLookupTargets)
        {
            var fk = animeEntity!.GetForeignKeys()
                .SingleOrDefault(x => x.PrincipalEntityType.ClrType == targetType);
            fk.Should().NotBeNull($"Anime should have a foreign key to {targetType.Name}");
            fk!.DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
        }
    }

    [Fact]
    public void HikkaDbContext_NotificationFirstSecondIndex_IsNonUnique()
    {
        using var dbContext = CreateInMemoryDbContext();

        var notificationEntity = dbContext.Model.FindEntityType(typeof(Notification));
        notificationEntity.Should().NotBeNull();

        var notificationPairIndexes = notificationEntity!.GetIndexes()
            .Where(idx => idx.Properties.Select(p => p.Name)
                .SequenceEqual([nameof(Notification.FirstId), nameof(Notification.SecondId)]))
            .ToList();

        notificationPairIndexes.Should().ContainSingle();
        notificationPairIndexes[0].IsUnique.Should().BeFalse();

        // Ensure other RelationModel entities still keep their unique pair index
        var tagAnimeEntity = dbContext.Model.FindEntityType(typeof(TagAnime));
        tagAnimeEntity.Should().NotBeNull();
        var tagAnimePairIndex = tagAnimeEntity!.GetIndexes()
            .Single(idx => idx.Properties.Select(p => p.Name)
                .SequenceEqual([nameof(TagAnime.FirstId), nameof(TagAnime.SecondId)]));
        tagAnimePairIndex.IsUnique.Should().BeTrue();
    }
}
