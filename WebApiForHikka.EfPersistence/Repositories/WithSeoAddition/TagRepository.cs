using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.Shared;
using WebApiForHikka.Application.WithSeoAddition.Tags;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;

public class TagRepository(HikkaDbContext dbContext)
    : CrudRepository<Tag>(dbContext), ITagRepository
{
    protected override IQueryable<Tag> ApplyIncludes(IQueryable<Tag> query)
    {
        return base.ApplyIncludes(query)
            .Include(e => e.ParentTag);
    }

    public virtual async Task<PaginatedCollection<Tag>> GetAllTagForCharactersAsync(
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        var query = DbContext.Set<Tag>().AsNoTracking().Where(e => e.IsCharacterTag == true);
        return await GetPaginatedTagsAsync(query, dto, cancellationToken);
    }

    public virtual async Task<PaginatedCollection<Tag>> GetAllGenresAsync(
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        var query = DbContext.Set<Tag>().AsNoTracking().Where(e => e.IsGenre == true);
        return await GetPaginatedTagsAsync(query, dto, cancellationToken);
    }

    private async Task<PaginatedCollection<Tag>> GetPaginatedTagsAsync(
        IQueryable<Tag> query,
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        return await PaginateAsync(query, dto, cancellationToken);
    }
}