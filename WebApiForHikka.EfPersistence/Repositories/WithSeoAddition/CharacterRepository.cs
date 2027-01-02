using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithSeoAddition.Characters;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;

public class CharacterRepository(HikkaDbContext dbContext) : CrudRepository<Character>(dbContext), ICharacterRepository
{
    protected override IQueryable<Character> ApplyIncludes(IQueryable<Character> query)
    {
        return base.ApplyIncludes(query)
            .Include(c => c.Tags).ThenInclude(t => t.SeoAddition)
            .Include(c => c.Tags).ThenInclude(t => t.ParentTag)
            .Include(c => c.Animes).ThenInclude(a => a.SeoAddition)
            .Include(c => c.Animes).ThenInclude(a => a.Kind).ThenInclude(k => k.SeoAddition)
            .Include(c => c.Animes).ThenInclude(a => a.Status).ThenInclude(s => s.SeoAddition)
            .Include(c => c.Animes).ThenInclude(a => a.Period).ThenInclude(p => p.SeoAddition)
            .Include(c => c.Animes).ThenInclude(a => a.RestrictedRating).ThenInclude(r => r.SeoAddition)
            .AsSplitQuery();
    }
}
