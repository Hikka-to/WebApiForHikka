using Microsoft.Extensions.DependencyInjection;
using Moq;
using WebApiForHikka.Application.Relation.UserAnimeLists;
using WebApiForHikka.Application.Relation.UserAnimeListTypes;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Dtos.Dto.Relation.UserAnimeLists;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.EfPersistence.Repositories.Relation;
using WebApiForHikka.EfPersistence.Repositories.WithoutSeoAddition;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedModels.Models.Relation;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Controllers.Shared;
using WebApiForHikka.WebApi.Controllers.Relation;

namespace WebApiForHikka.Test.Controllers.CrudControllers.Relation;

public class UserAnimeListControllerTest : CrudControllerBaseTest<
    UserAnimeListController,
    UserAnimeListRelationService,
    UserAnimeList,
    IUserAnimeListRelationRepository,
    UpdateUserAnimeListDto,
    CreateUserAnimeListDto,
    GetUserAnimeListDto,
    ReturnPageDto<GetUserAnimeListDto>
>
{
    protected override AllServicesInController GetAllServices(IServiceCollection alternativeServices)
    {
        var dbContext = GetDatabaseContext();

        var repository = new UserAnimeListRelationRepository(dbContext);
        var userManager = GetUserManager(dbContext);
        var roleManager = GetRoleManager(dbContext);

        var fileHelperMock = new Mock<IFileHelper>();

        alternativeServices.AddSingleton(dbContext);
        alternativeServices.AddSingleton(userManager);
        alternativeServices.AddSingleton(fileHelperMock.Object);
        alternativeServices.AddSingleton<IUserAnimeListTypeRepository, UserAnimeListTypeRepository>();
        alternativeServices.AddSingleton<IUserAnimeListTypeService, UserAnimeListTypeService>();
        alternativeServices.AddSingleton<IUserRepository, UserRepository>();
        alternativeServices.AddSingleton<IUserService, UserService>();
        alternativeServices.AddSingleton<IAnimeBackdropRepository, AnimeBackdropRepository>();
        alternativeServices.AddSingleton<IAnimeBackdropService, AnimeBackdropService>();
        alternativeServices.AddSingleton<IAnimeRepository, AnimeRepository>();
        alternativeServices.AddSingleton<IAnimeService, AnimeService>();

        return new AllServicesInController(new UserAnimeListRelationService(repository), userManager, roleManager);
    }

    protected override ICollection<UserAnimeList> GetCollectionOfModels(int howMany)
    {
        ICollection<UserAnimeList> userAnimeLists = new List<UserAnimeList>();
        for (var i = 0; i < howMany; ++i) userAnimeLists.Add(GetModelSample());
        return userAnimeLists;
    }

    protected override async Task<UserAnimeListController> GetController(
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var allServices = allServicesInController;

        return new UserAnimeListController(
            allServices.CrudService,
            Mapper,
            await GetHttpContextAccessForAdminUser(allServicesInController.UserManager,
                allServicesInController.RoleManager),
            alternativeServices.GetRequiredService<IUserAnimeListTypeService>(),
            alternativeServices.GetRequiredService<IUserService>(),
            alternativeServices.GetRequiredService<IAnimeService>()
        );
    }

    protected override void MutationBeforeDtoCreation(CreateUserAnimeListDto createDto,
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var userAnimeListType = GetUserAnimeListTypeModels.GetSample();
        var userAnimeListTypeService = alternativeServices.GetRequiredService<IUserAnimeListTypeService>();
        userAnimeListTypeService.CreateAsync(userAnimeListType, CancellationToken).Wait();

        var user = GetUserModels.GetSample();
        var suffix = Guid.NewGuid().ToString("N");
        user.UserName = $"user_{suffix}";
        user.Email = $"user_{suffix}@example.com";
        var userService = alternativeServices.GetRequiredService<IUserService>();
        userService.CreateAsync(user, CancellationToken).Wait();

        var anime = GetAnimeModels.GetSampleWithoutManyToMany();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();

        createDto.UserAnimeListTypeId = userAnimeListType.Id;
        createDto.UserId = user.Id;
        createDto.AnimeId = anime.Id;
    }

    protected override void MutationBeforeDtoUpdate(UpdateUserAnimeListDto updateDto,
        AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var userAnimeListType = GetUserAnimeListTypeModels.GetSample();
        var userAnimeListTypeService = alternativeServices.GetRequiredService<IUserAnimeListTypeService>();
        userAnimeListTypeService.CreateAsync(userAnimeListType, CancellationToken).Wait();

        var user = GetUserModels.GetSample();
        var suffix = Guid.NewGuid().ToString("N");
        user.UserName = $"user_{suffix}";
        user.Email = $"user_{suffix}@example.com";
        var userService = alternativeServices.GetRequiredService<IUserService>();
        userService.CreateAsync(user, CancellationToken).Wait();

        var anime = GetAnimeModels.GetSampleWithoutManyToMany();
        var animeService = alternativeServices.GetRequiredService<IAnimeService>();
        animeService.CreateAsync(anime, CancellationToken).Wait();

        updateDto.UserAnimeListTypeId = userAnimeListType.Id;
        updateDto.UserId = user.Id;
        updateDto.AnimeId = anime.Id;
    }


    protected override CreateUserAnimeListDto GetCreateDtoSample()
    {
        return GetUserAnimeListModels.GetCreateDtoSample();
    }

    protected override GetUserAnimeListDto GetGetDtoSample()
    {
        return GetUserAnimeListModels.GetGetDtoSample();
    }

    protected override UserAnimeList GetModelSample()
    {
        return GetUserAnimeListModels.GetSample();
    }

    protected override UpdateUserAnimeListDto GetUpdateDtoSample()
    {
        return GetUserAnimeListModels.GetUpdateDtoSample();
    }
}