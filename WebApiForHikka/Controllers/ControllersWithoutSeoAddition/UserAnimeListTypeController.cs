using WebApiForHikka.WebApi.Helpers;
using WebApiForHikka.Application.Relation.UserAnimeListTypes;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserAnimeListTypes;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

public class UserAnimeListTypeController(
    IUserAnimeListTypeService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor
)
    : CrudController
    <GetUserAnimeListTypeDto, UpdateUserAnimeListTypeDto, CreateUserAnimeListTypeDto, IUserAnimeListTypeService,
        UserAnimeListType>(crudService, mapper, httpContextAccessor)
{
}