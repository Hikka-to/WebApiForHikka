using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithSeoAddition.LanguageMediaplayers;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;

public class LanguageMediaplayerRepository(HikkaDbContext dbContext)
    : CrudRepository<LanguageMediaplayer>(dbContext), ILanguageMediaplayerRepository
{
    protected override IQueryable<LanguageMediaplayer> ApplyIncludes(IQueryable<LanguageMediaplayer> query)
    {
        return base.ApplyIncludes(query)
            .Include(lm => lm.Mediaplayer)
            .Include(lm => lm.Language).ThenInclude(l => l.SeoAddition)
            .Include(lm => lm.Episode).ThenInclude(e => e.SeoAddition)
            .Include(lm => lm.Format).ThenInclude(f => f.SeoAddition);
    }
}