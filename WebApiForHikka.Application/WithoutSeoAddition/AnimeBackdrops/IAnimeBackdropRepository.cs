using WebApiForHikka.Application.Shared;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;

namespace WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;

public interface IAnimeBackdropRepository : ICrudRepository<AnimeBackdrop>
{
    public Task<string?> GetImagePathAsync(Guid id);

    public IQueryable<AnimeBackdrop> GetAllBackdropForAnime(Guid id);

    public Task<List<AnimeBackdrop>> GetAllBackdropForAnimeAsync(Guid id, CancellationToken cancellationToken = default);

}