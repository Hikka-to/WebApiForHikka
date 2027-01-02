using Microsoft.Extensions.DependencyInjection;
using WebApiForHikka.Application.Relation.UserWatchHistories;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Dtos.Dto.Relation.WatchUserHistories;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.EfPersistence.Repositories.Relation;
using WebApiForHikka.SharedModels.Models.Relation;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Controllers.Shared;
using WebApiForHikka.WebApi.Controllers.Relation;

namespace WebApiForHikka.Test.Controllers.CrudControllers.Relation;

public class UserWatchHistoryControllerTest : CrudControllerBaseTest<
    UserWatchHistoryController,
    UserWatchHistoryService,
    UserWatchHistory,
    IUserWatchHistoryRepository,
    UpdateUserWatchHistoryDto,
    CreateUserWatchHistoryDto,
    GetUserWatchHistoryDto,
    ReturnPageDto<GetUserWatchHistoryDto>
>

{
    protected override AllServicesInController GetAllServices(IServiceCollection alternativeServices)
    {
        var dbContext = GetDatabaseContext();
        alternativeServices.AddSingleton(dbContext);

        var repository = new UserWatchHistoryRepository(dbContext);
        var userManager = GetUserManager(dbContext);
        var roleManager = GetRoleManager(dbContext);

        return new AllServicesInController(new UserWatchHistoryService(repository), userManager, roleManager);
    }

    protected override ICollection<UserWatchHistory> GetCollectionOfModels(int howMany)
    {
        ICollection<UserWatchHistory> seoAdditions = new List<UserWatchHistory>();
        for (var i = 0; i < howMany; ++i) seoAdditions.Add(GetModelSample());
        return seoAdditions;
    }

    protected override async Task<UserWatchHistoryController> GetController(
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var allServices = allServicesInController;

        return new UserWatchHistoryController(
            allServices.CrudService,
            Mapper,
            await GetHttpContextAccessForAdminUser(allServicesInController.UserManager,
                allServicesInController.RoleManager)
        );
    }


    protected override void MutationBeforeDtoCreation(CreateUserWatchHistoryDto createDto,
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var dbContext = alternativeServices.GetRequiredService<HikkaDbContext>();
        var user = GetUserModels.GetSample();
        var episode = GetEpisodeModels.GetSample();
        dbContext.Users.Add(user);
        dbContext.Episodes.Add(episode);
        dbContext.SaveChanges();
        createDto.UserId = user.Id;
        createDto.EpisodeId = episode.Id;
    }

    protected override void MutationBeforeDtoUpdate(UpdateUserWatchHistoryDto updateDto,
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var dbContext = alternativeServices.GetRequiredService<HikkaDbContext>();
        var user = GetUserModels.GetSample();
        var episode = GetEpisodeModels.GetSample();
        dbContext.Users.Add(user);
        dbContext.Episodes.Add(episode);
        dbContext.SaveChanges();
        updateDto.UserId = user.Id;
        updateDto.EpisodeId = episode.Id;
    }

    protected override CreateUserWatchHistoryDto GetCreateDtoSample()
    {
        return GetUserWatchHistoryModels.GetCreateDtoSample();
    }

    protected override GetUserWatchHistoryDto GetGetDtoSample()
    {
        return GetUserWatchHistoryModels.GetGetDtoSample();
    }

    protected override UserWatchHistory GetModelSample()
    {
        return GetUserWatchHistoryModels.GetSample();
    }

    protected override UpdateUserWatchHistoryDto GetUpdateDtoSample()
    {
        return GetUserWatchHistoryModels.GetUpdateDtoSample();
    }
}