using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;

public class AnimeRepository(HikkaDbContext dbContext) : CrudRepository<Anime>(dbContext), IAnimeRepository
{
    protected override IQueryable<Anime> ApplyIncludes(IQueryable<Anime> query)
    {
        return base.ApplyIncludes(query)
            .Include(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(a => a.Status).ThenInclude(s => s.SeoAddition)
            .Include(a => a.Period).ThenInclude(p => p.SeoAddition)
            .Include(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(a => a.Source).ThenInclude(s => s.SeoAddition)
            .Include(a => a.Tags).ThenInclude(t => t.SeoAddition)
            .Include(a => a.Tags).ThenInclude(t => t.ParentTag)
            .Include(a => a.Countries).ThenInclude(c => c.SeoAddition)
            .Include(a => a.Dubs).ThenInclude(d => d.SeoAddition)
            .Include(a => a.RelatedAnimeGroups)
            .Include(a => a.SeasonAnimeGroups)
            .Include(a => a.SimilarChildAnimes).ThenInclude(s => s.SeoAddition)
            .Include(a => a.SimilarChildAnimes).ThenInclude(s => s.Kind).ThenInclude(k => k.SeoAddition)
            .Include(a => a.SimilarChildAnimes).ThenInclude(s => s.Status).ThenInclude(st => st.SeoAddition)
            .Include(a => a.SimilarChildAnimes).ThenInclude(s => s.Period).ThenInclude(p => p.SeoAddition)
            .Include(a => a.SimilarChildAnimes).ThenInclude(s => s.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(a => a.SimilarParentAnimes)
            .Include(a => a.Characters).ThenInclude(c => c.SeoAddition)
            .Include(a => a.Characters).ThenInclude(c => c.Tags).ThenInclude(t => t.SeoAddition)
            .AsSplitQuery();
    }

    public string? GetPosterPath(Guid animeId)
    {
        return DbContext.Set<Anime>()
            .AsNoTracking()
            .Where(i => i.Id == animeId)
            .Select(i => i.PosterPath)
            .FirstOrDefault();
    }

    public async Task<string?> GetPosterPathAsync(Guid animeId)
    {
        return await DbContext.Set<Anime>()
            .AsNoTracking()
            .Where(i => i.Id == animeId)
            .Select(i => i.PosterPath)
            .FirstOrDefaultAsync();
    }
}