using WebApiForHikka.WebApi.Helpers;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.WithSeoAddition.Dubs;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Dubs;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;

public class DubController(
    IDubService crudService,
    ISeoAdditionService seoAdditionService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor)
    : CrudControllerForModelWithSeoAddition<
        GetDubDto,
        UpdateDubDto,
        CreateDubDto,
        IDubService,
        Dub
    >(crudService, seoAdditionService, mapper, httpContextAccessor);