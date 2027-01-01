using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories;

public class SeoAdditionRepository(HikkaDbContext dbContext)
    : CrudRepository<SeoAddition>(dbContext), ISeoAdditionRepository
{
    public bool CheckIfTheSeoAdditionExist(Guid id)
    {
        return DbContext.Set<SeoAddition>().Any(u => u.Id == id);
    }
}