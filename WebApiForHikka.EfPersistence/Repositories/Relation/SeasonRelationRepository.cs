using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.Relation.Seasons;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.Relation;

public class SeasonRelationRepository(HikkaDbContext dbContext)
    : CrudRelationRepository<Season, Anime, AnimeGroup>(dbContext), ISeasonRelationRepository
{
    protected override IQueryable<Season> ApplyIncludes(IQueryable<Season> query)
    {
        return query
            .Include(s => s.First).ThenInclude(a => a.SeoAddition)
            .Include(s => s.First).ThenInclude(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(s => s.First).ThenInclude(a => a.Status).ThenInclude(st => st.SeoAddition)
            .Include(s => s.First).ThenInclude(a => a.Period).ThenInclude(p => p.SeoAddition)
            .Include(s => s.First).ThenInclude(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(s => s.First).ThenInclude(a => a.Source).ThenInclude(src => src.SeoAddition)
            .Include(s => s.Second);
    }
}