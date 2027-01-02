using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeVideos;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class AnimeVideoRepository(HikkaDbContext context) : CrudRepository<AnimeVideo>(context), IAnimeVideoRepository
{
    protected override IQueryable<AnimeVideo> ApplyIncludes(IQueryable<AnimeVideo> query)
    {
        return query.Include(av => av.AnimeVideoKind);
    }
}