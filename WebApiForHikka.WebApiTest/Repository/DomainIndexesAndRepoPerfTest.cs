using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.EfPersistence.Repositories.Relation;
using WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Shared;

namespace WebApiForHikka.Test.Repository;

public class DomainIndexesAndRepoPerfTest : SharedTest
{
    private static HikkaDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<HikkaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new HikkaDbContext(options);
    }

    [Fact]
    public void HikkaDbContext_CommentLike_HasUniqueCompositeIndexOnCommentIdAndUserId()
    {
        using var dbContext = CreateInMemoryDbContext();

        var entity = dbContext.Model.FindEntityType(typeof(CommentLike));
        entity.Should().NotBeNull();

        var compositeIndex = entity!.GetIndexes()
            .SingleOrDefault(idx => idx.Properties.Select(p => p.Name)
                .SequenceEqual(["CommentId", "UserId"]));

        compositeIndex.Should().NotBeNull();
        compositeIndex!.IsUnique.Should().BeTrue();
    }

    [Fact]
    public void HikkaDbContext_ReviewLike_HasUniqueCompositeIndexOnReviewIdAndUserId()
    {
        using var dbContext = CreateInMemoryDbContext();

        var entity = dbContext.Model.FindEntityType(typeof(ReviewLike));
        entity.Should().NotBeNull();

        var compositeIndex = entity!.GetIndexes()
            .SingleOrDefault(idx => idx.Properties.Select(p => p.Name)
                .SequenceEqual(["ReviewId", "UserId"]));

        compositeIndex.Should().NotBeNull();
        compositeIndex!.IsUnique.Should().BeTrue();
    }

    [Fact]
    public void HikkaDbContext_SeoAddition_HasIndexOnSlug()
    {
        using var dbContext = CreateInMemoryDbContext();

        var entity = dbContext.Model.FindEntityType(typeof(SeoAddition));
        entity.Should().NotBeNull();

        var slugIndex = entity!.GetIndexes()
            .SingleOrDefault(idx => idx.Properties.Select(p => p.Name)
                .SequenceEqual([nameof(SeoAddition.Slug)]));

        slugIndex.Should().NotBeNull();
    }

    [Fact]
    public async Task CrudRepository_GetAllModelsByIdsAsync_EmptyIds_ShortCircuitsWithoutQuerying()
    {
        var dbContext = GetDatabaseContext();
        var repository = new StatusRepository(dbContext);
        await repository.AddAsync(GetStatusModels.GetSample(), CancellationToken);

        using var canceledCts = new CancellationTokenSource();
        await canceledCts.CancelAsync();

        // Short-circuiting before EF Core ToListAsync means even a canceled token returns immediately.
        var result = await repository.GetAllModelsByIdsAsync([], canceledCts.Token);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Episode_Duration_UsesIntMaxValueRangeAttribute()
    {
        var durationProperty = typeof(Episode).GetProperty(nameof(Episode.Duration));
        durationProperty.Should().NotBeNull();

        var rangeAttribute = durationProperty!
            .GetCustomAttributes(typeof(RangeAttribute), inherit: false)
            .OfType<RangeAttribute>()
            .SingleOrDefault();

        rangeAttribute.Should().NotBeNull();
        rangeAttribute!.Minimum.Should().Be(0);
        rangeAttribute.Maximum.Should().Be(int.MaxValue);
        rangeAttribute.IsValid(0).Should().BeTrue();
        rangeAttribute.IsValid(1440).Should().BeTrue();
        rangeAttribute.IsValid(-1).Should().BeFalse();
    }

    [Fact]
    public async Task AnimeRepository_GetPosterPathAndAsync_ReturnProjectedPathWithoutTracking()
    {
        var dbContext = GetDatabaseContext();
        var repository = new AnimeRepository(dbContext);

        var anime = GetAnimeModels.GetSampleWithoutManyToMany();
        anime.PosterPath = "/posters/test-poster.webp";
        await repository.AddAsync(anime, CancellationToken);
        dbContext.ChangeTracker.Clear();

        var syncPath = repository.GetPosterPath(anime.Id);
        var asyncPath = await repository.GetPosterPathAsync(anime.Id);
        var missingPath = await repository.GetPosterPathAsync(Guid.NewGuid());

        syncPath.Should().Be("/posters/test-poster.webp");
        asyncPath.Should().Be("/posters/test-poster.webp");
        missingPath.Should().BeNull();
        dbContext.ChangeTracker.Entries<Anime>().Should().BeEmpty();
    }

    [Fact]
    public async Task SeoAdditionRepository_CheckIfTheSeoAdditionExist_UsesExistsCheck()
    {
        var dbContext = GetDatabaseContext();
        var repository = new SeoAdditionRepository(dbContext);

        var seo = new SeoAddition
        {
            Slug = "test-seo-slug",
            Title = "Test Title",
            Description = "Test Description"
        };
        await repository.AddAsync(seo, CancellationToken);
        dbContext.ChangeTracker.Clear();

        repository.CheckIfTheSeoAdditionExist(seo.Id).Should().BeTrue();
        repository.CheckIfTheSeoAdditionExist(Guid.NewGuid()).Should().BeFalse();
        dbContext.ChangeTracker.Entries<SeoAddition>().Should().BeEmpty();
    }

    [Fact]
    public async Task CrudRelationRepository_CheckAndCancellationTokenForwarding_WorkCorrectly()
    {
        var dbContext = GetDatabaseContext();
        var animeRepo = new AnimeRepository(dbContext);
        var tagRepo = new TagRepository(dbContext);
        var relationRepo = new TagAnimeRelationRepository(dbContext);

        var anime = GetAnimeModels.GetSampleWithoutManyToMany();
        var tag = GetTagModels.GetModelSample();
        await animeRepo.AddAsync(anime, CancellationToken);
        await tagRepo.AddAsync(tag, CancellationToken);
        dbContext.ChangeTracker.Clear();

        relationRepo.CheckIfModelsWithThisIdsExist(tag.Id, anime.Id).Should().BeTrue();
        relationRepo.CheckIfModelsWithThisIdsExist(tag.Id, Guid.NewGuid()).Should().BeFalse();
        relationRepo.CheckIfModelsWithThisIdsExist(Guid.NewGuid(), anime.Id).Should().BeFalse();

        using var canceledCts = new CancellationTokenSource();
        await canceledCts.CancelAsync();

        var getAct = () => relationRepo.GetAsync(tag.Id, anime.Id, canceledCts.Token);
        var deleteAct = () => relationRepo.DeleteAsync(tag.Id, anime.Id, canceledCts.Token);

        await getAct.Should().ThrowAsync<OperationCanceledException>();
        await deleteAct.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void DomainHardening_UnusedCloneAndLazyLoadingStringPropertiesRemoved()
    {
        typeof(User).GetInterfaces().Should().NotContain(typeof(ICloneable));
        typeof(User).GetMethod("Clone").Should().BeNull();

        typeof(Anime).GetProperty("TagsString").Should().BeNull();
        typeof(Anime).GetProperty("CountriesString").Should().BeNull();
        typeof(Anime).GetProperty("DubsString").Should().BeNull();
    }
}
