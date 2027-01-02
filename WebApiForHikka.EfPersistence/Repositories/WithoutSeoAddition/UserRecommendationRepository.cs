using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class UserRecommendationRepository(HikkaDbContext dbContext)
    : CrudRepository<UserRecommendation>(dbContext), IUserRecommendationRepository
{
    protected override IQueryable<UserRecommendation> ApplyIncludes(IQueryable<UserRecommendation> query)
    {
        return query
            .Include(ur => ur.User)
            .Include(ur => ur.Anime).ThenInclude(a => a.SeoAddition)
            .Include(ur => ur.Anime).ThenInclude(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(ur => ur.Anime).ThenInclude(a => a.Status).ThenInclude(s => s.SeoAddition)
            .Include(ur => ur.Anime).ThenInclude(a => a.Period).ThenInclude(p => p.SeoAddition)
            .Include(ur => ur.Anime).ThenInclude(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(ur => ur.Anime).ThenInclude(a => a.Source).ThenInclude(src => src.SeoAddition);
    }
}