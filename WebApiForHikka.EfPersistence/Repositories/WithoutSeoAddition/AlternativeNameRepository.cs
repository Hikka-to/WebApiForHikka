using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.AlternativeNames;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class AlternativeNameRepository(HikkaDbContext dbContext)
    : CrudRepository<AlternativeName>(dbContext), IAlternativeNameRepository
{
    protected override IQueryable<AlternativeName> ApplyIncludes(IQueryable<AlternativeName> query)
    {
        return query.Include(an => an.Anime);
    }
}