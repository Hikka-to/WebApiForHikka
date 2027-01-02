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
    public override async Task<ICollection<Tag>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await DbContext.Set<Tag>().IgnoreAutoIncludes().Include(e => e.ParentTag)
            .ToArrayAsync(cancellationToken);
    }

    public virtual async Task<PaginatedCollection<Tag>> GetAllTagForCharactersAsync(
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        var query = DbContext.Set<Tag>().Where(e => e.IsCharacterTag == true).AsQueryable();
        return await GetPaginatedTagsAsync(query, dto, cancellationToken);
    }

    public virtual async Task<PaginatedCollection<Tag>> GetAllGenresAsync(
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        var query = DbContext.Set<Tag>().Where(e => e.IsGenre == true).AsQueryable();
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