using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Domain.Models.Relation;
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
}
