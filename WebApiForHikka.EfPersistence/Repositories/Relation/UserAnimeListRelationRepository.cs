using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.Relation.UserAnimeLists;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.Relation;

public class UserAnimeListRelationRepository(HikkaDbContext dbContext)
    : CrudRelationRepository<UserAnimeList, User, Anime>(dbContext), IUserAnimeListRelationRepository
{
    protected override IQueryable<UserAnimeList> ApplyIncludes(IQueryable<UserAnimeList> query)
    {
        return query
            .Include(ual => ual.UserAnimeListType)
            .Include(ual => ual.First)
            .Include(ual => ual.Second).ThenInclude(a => a.SeoAddition)
            .Include(ual => ual.Second).ThenInclude(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(ual => ual.Second).ThenInclude(a => a.Status).ThenInclude(s => s.SeoAddition)
            .Include(ual => ual.Second).ThenInclude(a => a.Period).ThenInclude(p => p.SeoAddition)
            .Include(ual => ual.Second).ThenInclude(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .Include(ual => ual.Second).ThenInclude(a => a.Source).ThenInclude(src => src.SeoAddition);
    }
}