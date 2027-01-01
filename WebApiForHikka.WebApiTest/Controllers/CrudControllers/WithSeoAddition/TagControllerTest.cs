using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.WithSeoAddition.Tags;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Tags;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedModels.Models.WithSeoAddtion;
using WebApiForHikka.Test.Controllers.Shared;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;

namespace WebApiForHikka.Test.Controllers.CrudControllers.WithSeoAddition;

public class TagControllerTest : CrudControllerBaseWithSeoAddition<
    TagController,
    TagService,
    Tag,
    ITagRepository,
    UpdateTagDto,
    CreateTagDto,
    GetTagDto,
    ReturnPageDto<GetTagDto>
>
{
    protected override AllServicesInControllerWithSeoAddition GetAllServices(IServiceCollection alternativeServices)
    {
        var dbContext = GetDatabaseContext();

        var seoAdditionRepository = new SeoAdditionRepository(dbContext);
        var tagRepository = new TagRepository(dbContext);
        var userManager = GetUserManager(dbContext);
        var roleManager = GetRoleManager(dbContext);

        return new AllServicesInControllerWithSeoAddition(new TagService(tagRepository),
            new SeoAdditionService(seoAdditionRepository), userManager, roleManager);
    }


    protected override async Task<TagController> GetController(AllServicesInController allServicesInController,
        IServiceProvider alternativeServices)
    {
        var allServices = allServicesInController as AllServicesInControllerWithSeoAddition ??
                          throw new Exception("method getController in TagControllerTest");

        return new TagController(
            allServices.CrudService,
            allServices.SeoAdditionService,
            Mapper,
            await GetHttpContextAccessForAdminUser(allServicesInController.UserManager,
                allServicesInController.RoleManager)
        );
    }


    protected override CreateTagDto GetCreateDtoSample()
    {
        return GetTagModels.GetCreateDtoSample();
    }

    protected override GetTagDto GetGetDtoSample()
    {
        return GetTagModels.GetGetDtoSample();
    }

    protected override Tag GetModelSample()
    {
        return GetTagModels.GetModelSample();
    }

    protected override UpdateTagDto GetUpdateDtoSample()
    {
        return GetTagModels.GetUpdateDtoSample();
    }

    [Fact]
    public async Task TagController_GetAllGenres_ReturnsOnlyGenreTags()
    {
        var serviceCollection = new ServiceCollection();
        var services = GetAllServices(serviceCollection);
        var serviceProvider = serviceCollection.BuildServiceProvider();
        var controller = await GetController(services, serviceProvider);

        var genreTag = GetModelSample();
        genreTag.IsGenre = true;
        genreTag.Name = "ActionGenre";

        var nonGenreTag = GetModelSample();
        nonGenreTag.IsGenre = false;
        nonGenreTag.Name = "NotAGenre";

        await services.CrudService.CreateAsync(genreTag, CancellationToken);
        await services.CrudService.CreateAsync(nonGenreTag, CancellationToken);

        var pagination = new WebApiForHikka.Dtos.Dto.SharedDtos.FilterPaginationDto
        {
            Filters = [],
            Sorts = [],
            PageNumber = 1,
            PageSize = 10
        };

        var result = await controller.GetAllGenres(pagination, CancellationToken) as OkObjectResult;

        result.Should().NotBeNull();
        var page = result!.Value.Should().BeOfType<ReturnPageDto<GetTagDto>>().Subject;
        page.Total.Should().Be(1);
        page.Models.Should().ContainSingle(t => t.Id == genreTag.Id && t.IsGenre);
    }

    [Fact]
    public async Task TagController_GetAllGenresAndCharacterTags_ValidateModelState()
    {
        var serviceCollection = new ServiceCollection();
        var services = GetAllServices(serviceCollection);
        var serviceProvider = serviceCollection.BuildServiceProvider();
        var controller = await GetController(services, serviceProvider);

        controller.ModelState.AddModelError("PageSize", "Invalid");

        var pagination = new WebApiForHikka.Dtos.Dto.SharedDtos.FilterPaginationDto
        {
            Filters = [],
            Sorts = [],
            PageNumber = 1,
            PageSize = 10
        };

        var genresResult = await controller.GetAllGenres(pagination, CancellationToken);
        var characterTagsResult = await controller.GetAllTagsForCharacters(pagination, CancellationToken);

        genresResult.Should().BeOfType<BadRequestObjectResult>();
        characterTagsResult.Should().BeOfType<BadRequestObjectResult>();
    }
}