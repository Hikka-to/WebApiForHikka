using FluentAssertions;
using WebApiForHikka.Constants.Shared;
using WebApiForHikka.Domain;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Shared;

namespace WebApiForHikka.Test.Repository;

public class CrudRepositoryReliabilityTest : SharedTest
{
    [Fact]
    public async Task GetAllAsync_EmptySorts_AppliesDeterministicIdOrderingAcrossPages()
    {
        var dbContext = GetDatabaseContext();
        var repository = new StatusRepository(dbContext);

        var ids = new[]
        {
            Guid.Parse("00000000-0000-0000-0000-000000000004"),
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Guid.Parse("00000000-0000-0000-0000-000000000003"),
            Guid.Parse("00000000-0000-0000-0000-000000000002")
        };

        foreach (var id in ids)
        {
            var sample = GetStatusModels.GetSample();
            sample.Id = id;
            await repository.AddAsync(sample, CancellationToken);
        }

        var page1 = await repository.GetAllAsync(new FilterPagination(1, 2), CancellationToken);
        var page2 = await repository.GetAllAsync(new FilterPagination(2, 2), CancellationToken);

        page1.Total.Should().Be(4);
        page2.Total.Should().Be(4);

        var combinedIds = page1.Models.Concat(page2.Models).Select(m => m.Id).ToList();
        combinedIds.Should().BeInAscendingOrder();
        combinedIds.Should().Equal(ids.OrderBy(id => id));
    }

    [Fact]
    public async Task GetAllAsync_InvalidPaginationBounds_AreClampedAndOverflowSafe()
    {
        var dbContext = GetDatabaseContext();
        var repository = new StatusRepository(dbContext);

        for (var i = 0; i < 60; i++)
        {
            await repository.AddAsync(GetStatusModels.GetSample(), CancellationToken);
        }

        // Negative PageNumber and PageSize clamp to (1, 1)
        var negativeResult = await repository.GetAllAsync(new FilterPagination(-5, -10), CancellationToken);
        negativeResult.Total.Should().Be(60);
        negativeResult.Models.Should().HaveCount(SharedNumberConstatnts.MinPageSize);

        // Zero PageNumber and PageSize clamp to (1, 1)
        var zeroResult = await repository.GetAllAsync(new FilterPagination(0, 0), CancellationToken);
        zeroResult.Total.Should().Be(60);
        zeroResult.Models.Should().HaveCount(SharedNumberConstatnts.MinPageSize);

        // Excessive PageSize clamps to MaxPageSize (50)
        var oversizedResult = await repository.GetAllAsync(new FilterPagination(1, 500), CancellationToken);
        oversizedResult.Total.Should().Be(60);
        oversizedResult.Models.Should().HaveCount(SharedNumberConstatnts.MaxPageSize);

        // Huge PageNumber does not overflow (PageNumber - 1) * PageSize
        var overflowResult = await repository.GetAllAsync(
            new FilterPagination(int.MaxValue, SharedNumberConstatnts.MaxPageSize),
            CancellationToken);
        overflowResult.Total.Should().Be(60);
        overflowResult.Models.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_EmptyInnerFilterGroup_DoesNotThrow()
    {
        var dbContext = GetDatabaseContext();
        var repository = new StatusRepository(dbContext);
        await repository.AddAsync(GetStatusModels.GetSample(), CancellationToken);

        var dto = new FilterPagination(1, 10)
        {
            Filters = [[]]
        };

        var result = await repository.GetAllAsync(dto, CancellationToken);

        result.Total.Should().Be(1);
        result.Models.Should().HaveCount(1);
    }

    [Fact]
    public async Task UpdateAsync_DefaultEmptySkipNavigations_DoesNotWipeExistingCollections()
    {
        var dbContext = GetDatabaseContext();
        var repository = new AnimeRepository(dbContext);

        var anime = GetAnimeModels.GetSample();
        var id = await repository.AddAsync(anime, CancellationToken);

        // Construct an update model with default empty collections (Tags/Countries/Dubs = [])
        var updateModel = GetAnimeModels.GetSampleForUpdateWithoutManyToMany();
        updateModel.Id = id;

        await repository.UpdateAsync(updateModel, CancellationToken);

        var updated = await repository.GetAsync(id, CancellationToken);
        updated.Should().NotBeNull();
        updated!.Name.Should().Be(updateModel.Name);
        updated.Tags.Should().HaveCount(1);
        updated.Countries.Should().HaveCount(1);
        updated.Dubs.Should().HaveCount(1);
    }
}
