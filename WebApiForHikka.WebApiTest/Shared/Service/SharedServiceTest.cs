using FluentAssertions;
using WebApiForHikka.Application.Shared;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.Test.Shared.Service;

public abstract class SharedServiceTest<TModel, TService>
    : SharedTest
    where TModel : class, IModel
    where TService : ICrudService<TModel>
{
    protected abstract TModel GetSample();
    protected abstract TModel GetSampleForUpdate();
    protected abstract TService GetService(HikkaDbContext hikkaDbContext);

    [Fact]
    public virtual async Task Service_CreateAsync_ReturnsModelAndId()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var service = GetService(dbContext);
        var sample = GetSample();

        // Act
        var result = await service.CreateAsync(sample, CancellationToken);

        // Assert
        result.Should().NotBeEmpty();
        var addedStatus = await service.GetAsync(result, CancellationToken);
        addedStatus.Should().NotBeNull();
        addedStatus.Should().BeEquivalentTo(sample);
    }

    [Fact]
    public virtual async Task Service_DeleteAsync_DeleteModel()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var service = GetService(dbContext);
        var model = GetSample();

        // Act
        var result = await service.CreateAsync(model, CancellationToken);

        await service.DeleteAsync(result, CancellationToken);

        // Assert
        var deletedModel = await service.GetAsync(result, CancellationToken);
        deletedModel.Should().BeNull();
    }

    [Fact]
    public virtual async Task Service_GetAllAsync_ReturnsPage()
    {
        // Arrange
        var data = new List<TModel> { GetSample(), GetSample() };
        var dbContext = GetDatabaseContext();
        var service = GetService(dbContext);
        foreach (var i in data) await service.CreateAsync(i, CancellationToken);
        var dto = new FilterPagination { PageNumber = 1, PageSize = 1 };

        // Act
        var result = await service.GetAllAsync(dto, CancellationToken);

        // Assert
        Assert.Single(result.Models);
    }


    [Fact]
    public async Task Service_GetAllModelsByIdsAsync_ReturnsModelsByIds()
    {
        // Arrange
        var data = new List<TModel> { GetSample(), GetSample() };
        var dbContext = GetDatabaseContext();

        var service = GetService(dbContext);
        foreach (var i in data) await service.CreateAsync(i, CancellationToken);
        var ids = data.Select(m => m.Id).ToList();

        // Act
        var result = await service.GetAllModelsByIdsAsync(ids, CancellationToken);

        // Assert
        Assert.Equal(ids.Count, result.Count());
    }

    [Fact]
    public virtual async Task Service_GetAsync_ReturnsModel()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var service = GetService(dbContext);
        var sample = GetSample();
        var id = await service.CreateAsync(sample, CancellationToken);
        sample.Id = id;

        // Act
        var result = await service.GetAsync(id, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(sample);
    }

    [Fact]
    public virtual async Task Service_UpdateAsync_UpdateModel()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var service = GetService(dbContext);
        var sample = GetSample();
        var id = await service.CreateAsync(sample, CancellationToken);
        sample.Id = id;
        var createdAtProperty = typeof(TModel).GetProperty("CreatedAt");
        var updatedAtProperty = typeof(TModel).GetProperty("UpdatedAt");
        var originalCreatedAt = createdAtProperty?.GetValue(sample) as DateTime?;
        var originalUpdatedAt = updatedAtProperty?.GetValue(sample) as DateTime?;
        var updatedSample = GetSampleForUpdate();
        updatedSample.Id = id;

        // Act
        await service.UpdateAsync(updatedSample, CancellationToken);

        var result = await service.GetAsync(id, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        if (originalCreatedAt.HasValue)
        {
            var actualCreatedAt = createdAtProperty!.GetValue(result) as DateTime?;
            actualCreatedAt.Should().NotBeNull();
            actualCreatedAt!.Value.Should().BeCloseTo(originalCreatedAt.Value, TimeSpan.FromSeconds(1));
        }

        if (originalUpdatedAt.HasValue)
        {
            var actualUpdatedAt = updatedAtProperty!.GetValue(result) as DateTime?;
            actualUpdatedAt.Should().NotBeNull();
            actualUpdatedAt!.Value.Should().BeOnOrAfter(originalUpdatedAt.Value);
        }

        result.Should().BeEquivalentTo(updatedSample,
            options => options.Excluding(info => info.Path == "CreatedAt" || info.Path == "UpdatedAt"));
    }
}