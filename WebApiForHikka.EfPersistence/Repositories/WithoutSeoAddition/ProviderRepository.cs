using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.Providers;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class ProviderRepository(HikkaDbContext dbContext)
    : CrudRepository<Provider>(dbContext), IProviderRepository
{
    protected override IQueryable<Provider> ApplyIncludes(IQueryable<Provider> query)
    {
        return query
            .Include(p => p.Anime).ThenInclude(a => a.SeoAddition)
            .Include(p => p.Anime).ThenInclude(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(p => p.Anime).ThenInclude(a => a.Status).ThenInclude(s => s.SeoAddition)
            .Include(p => p.Anime).ThenInclude(a => a.Period).ThenInclude(per => per.SeoAddition)
            .Include(p => p.Anime).ThenInclude(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(p => p.Anime).ThenInclude(a => a.Source).ThenInclude(src => src.SeoAddition);
    }
}