using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class AnimeBackdropRepository(HikkaDbContext dbContext)
    : CrudRepository<AnimeBackdrop>(dbContext), IAnimeBackdropRepository
{
    protected override IQueryable<AnimeBackdrop> ApplyIncludes(IQueryable<AnimeBackdrop> query)
    {
        return query.Include(ab => ab.Anime);
    }

    public IQueryable<AnimeBackdrop> GetAllBackdropForAnime(Guid id)
    {
        return ApplyIncludes(DbContext.Set<AnimeBackdrop>()).Where(i => i.Anime.Id == id);
    }

    public Task<List<AnimeBackdrop>> GetAllBackdropForAnimeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ApplyIncludes(DbContext.Set<AnimeBackdrop>().AsNoTracking())
            .Where(i => i.Anime.Id == id)
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> GetImagePathAsync(Guid id)
    {
        return await DbContext.Set<AnimeBackdrop>()
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => i.Path)
            .FirstOrDefaultAsync();
    }
}