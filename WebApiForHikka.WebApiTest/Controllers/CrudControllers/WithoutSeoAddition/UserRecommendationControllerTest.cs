using Microsoft.Extensions.DependencyInjection;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Controllers.Shared;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

namespace WebApiForHikka.Test.Controllers.CrudControllers.WithoutSeoAddition;

public class UserRecommendationControllerTest : CrudControllerBaseTest<
    UserRecommendationController,
    UserRecommendationService,
    UserRecommendation,
    IUserRecommendationRepository,
    UpdateUserRecommendationDto,
    CreateUserRecommendationDto,
    GetUserRecommendationDto,
    ReturnPageDto<GetUserRecommendationDto>
>
{
    protected override AllServicesInController GetAllServices(IServiceCollection alternativeServices)
    {
        var dbContext = GetDatabaseContext();

        var repository = new UserRecommendationRepository(dbContext);
        var userManager = GetUserManager(dbContext);
        var roleManager = GetRoleManager(dbContext);

        alternativeServices.AddSingleton(dbContext);
        alternativeServices.AddSingleton(userManager);
        alternativeServices.AddSingleton<IFileHelper, FileHelper>();
        alternativeServices.AddSingleton<IUserRepository, UserRepository>();
        alternativeServices.AddSingleton<IUserService, UserService>();
        alternativeServices.AddSingleton<IAnimeRepository, AnimeRepository>();
        alternativeServices.AddSingleton<IAnimeService, AnimeService>();
        alternativeServices.AddSingleton<IAnimeBackdropRepository, AnimeBackdropRepository>();
        alternativeServices.AddSingleton<IAnimeBackdropService, AnimeBackdropService>();
        alternativeServices.AddSingleton<IUserRecommendationRepository, UserRecommendationRepository>();
        alternativeServices.AddSingleton<IUserRecommendationService, UserRecommendationService>();

        return new AllServicesInController(new UserRecommendationService(repository),
            userManager,
            roleManager
        );
    }

    protected override async Task<UserRecommendationController> GetController(
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var allServices = allServicesInController;

        return new UserRecommendationController(
            allServices.CrudService,
            Mapper,
            await GetHttpContextAccessForAdminUser(allServicesInController.UserManager,
                allServicesInController.RoleManager),
            alternativeServices.GetRequiredService<IUserService>(),
            alternativeServices.GetRequiredService<IAnimeService>()
        );
    }

    protected override void MutationBeforeDtoCreation(CreateUserRecommendationDto createDto,
        AllServicesInController allServicesInController, IServiceProvider alternativeServices)
    {
        var user = SampleUser;
        var anime = GetAnimeModels.GetSample();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();

        createDto.UserId = user.Id;
        createDto.AnimeId = anime.Id;
    }

    protected override void MutationBeforeDtoUpdate(UpdateUserRecommendationDto updateDto,
        AllServicesInController allServicesInController, IServiceProvider alternativeServices)
    {
        var user = SampleUser;
        var anime = GetAnimeModels.GetSample();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();

        updateDto.UserId = user.Id;
        updateDto.AnimeId = anime.Id;
    }

    protected override CreateUserRecommendationDto GetCreateDtoSample()
    {
        return GetUserRecommendationModels.GetCreateSampleDto();
    }

    protected override GetUserRecommendationDto GetGetDtoSample()
    {
        return GetUserRecommendationModels.GetGetDtoSample();
    }

    protected override UpdateUserRecommendationDto GetUpdateDtoSample()
    {
        return GetUserRecommendationModels.GetUpdateDtoSample();
    }

    protected override UserRecommendation GetModelSample()
    {
        return GetUserRecommendationModels.GetSample();
    }
}