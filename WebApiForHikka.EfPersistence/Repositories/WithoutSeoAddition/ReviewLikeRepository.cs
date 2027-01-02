using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;

public class ReviewLikeRepository(HikkaDbContext dbContext)
    : CrudRepository<ReviewLike>(dbContext), IReviewLikeRepository
{
    protected override IQueryable<ReviewLike> ApplyIncludes(IQueryable<ReviewLike> query)
    {
        return query
            .Include(rl => rl.Review).ThenInclude(r => r.AnimeRating)
            .Include(rl => rl.User);
    }
}