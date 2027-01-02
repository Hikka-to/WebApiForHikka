using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.EpisodeImages;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class EpisodeImageRepository(HikkaDbContext dbContext)
    : CrudRepository<EpisodeImage>(dbContext), IEpisodeImageRepository
{
    protected override IQueryable<EpisodeImage> ApplyIncludes(IQueryable<EpisodeImage> query)
    {
        return query.Include(ei => ei.Episode);
    }

    public IQueryable<EpisodeImage> GetEpisodeImagesForEpisode(Guid id)
    {
        return ApplyIncludes(DbContext.Set<EpisodeImage>()).Where(i => i.Episode.Id == id);
    }

    public Task<List<EpisodeImage>> GetEpisodeImagesForEpisodeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return ApplyIncludes(DbContext.Set<EpisodeImage>().AsNoTracking())
            .Where(i => i.Episode.Id == id)
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> GetImagePath(Guid id)
    {
        return await DbContext.Set<EpisodeImage>()
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => i.Path)
            .FirstOrDefaultAsync();
    }
}