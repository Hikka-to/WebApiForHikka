using Microsoft.Extensions.DependencyInjection;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithoutSeoAddition.Providers;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Providers;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Controllers.Shared;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

namespace WebApiForHikka.Test.Controllers.CrudControllers.WithoutSeoAddition;

public class ProviderControllerTest : CrudControllerBaseTest<
    ProviderController,
    ProviderService,
    Provider,
    IProviderRepository,
    UpdateProviderDto,
    CreateProviderDto,
    GetProviderDto,
    ReturnPageDto<GetProviderDto>
>
{
    protected override AllServicesInController GetAllServices(IServiceCollection alternativeServices)
    {
        var dbContext = GetDatabaseContext();


        var repository = new ProviderRepository(dbContext);
        var userManager = GetUserManager(dbContext);
        var roleManager = GetRoleManager(dbContext);

        alternativeServices.AddSingleton(dbContext);
        alternativeServices.AddSingleton<IProviderRepository, ProviderRepository>();
        alternativeServices.AddSingleton<IProviderService, ProviderService>();
        alternativeServices.AddSingleton<IAnimeRepository, AnimeRepository>();
        alternativeServices.AddSingleton<IAnimeService, AnimeService>();
        alternativeServices.AddSingleton<IAnimeBackdropRepository, AnimeBackdropRepository>();
        alternativeServices.AddSingleton<IAnimeBackdropService, AnimeBackdropService>();
        alternativeServices.AddSingleton<IFileHelper, FileHelper>();


        return new AllServicesInController(new ProviderService(repository),
            userManager,
            roleManager
        );
    }

    protected override async Task<ProviderController> GetController(AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var allServices = allServicesInController;


        return new ProviderController(
            allServices.CrudService,
            Mapper,
            await GetHttpContextAccessForAdminUser(allServicesInController.UserManager,
                allServicesInController.RoleManager),
            alternativeServices.GetRequiredService<IAnimeService>()
        );
    }

    protected override void MutationBeforeDtoCreation(CreateProviderDto createDto,
        AllServicesInController allServicesInController, IServiceProvider alternativeServices)
    {
        var anime = GetAnimeModels.GetSample();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();
        createDto.AnimeId = anime.Id;
    }

    protected override void MutationBeforeDtoUpdate(UpdateProviderDto updateDto,
        AllServicesInController allServicesInController, IServiceProvider alternativeServices)
    {
        var anime = GetAnimeModels.GetSample();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();
        updateDto.AnimeId = anime.Id;
    }


    protected override CreateProviderDto GetCreateDtoSample()
    {
        return GetProviderModels.GetCreateSampleDto();
    }

    protected override GetProviderDto GetGetDtoSample()
    {
        return GetProviderModels.GetGetDtoSample();
    }

    protected override UpdateProviderDto GetUpdateDtoSample()
    {
        return GetProviderModels.GetUpdateDtoSample();
    }

    protected override Provider GetModelSample()
    {
        return GetProviderModels.GetSample();
    }
}