using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.EpisodeImages;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class EpisodeImageRepository(HikkaDbContext dbContext)
    : CrudRepository<EpisodeImage>(dbContext), IEpisodeImageRepository
{
    public IQueryable<EpisodeImage> GetEpisodeImagesForEpisode(Guid id)
    {
        return DbContext.Set<EpisodeImage>().Where(i => i.Episode.Id == id);
    }

    public Task<List<EpisodeImage>> GetEpisodeImagesForEpisodeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return DbContext.Set<EpisodeImage>().Where(i => i.Episode.Id == id).ToListAsync(cancellationToken);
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