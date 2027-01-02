using WebApiForHikka.WebApi.Helpers;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.WithSeoAddition.Kinds;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Kinds;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;

public class KindController(
    IKindService crudService,
    ISeoAdditionService seoAdditionService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor)
    : CrudControllerForModelWithSeoAddition<
        GetKindDto,
        UpdateKindDto,
        CreateKindDto,
        IKindService,
        Kind
    >(crudService, seoAdditionService, mapper, httpContextAccessor);