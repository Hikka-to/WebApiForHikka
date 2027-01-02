using WebApiForHikka.WebApi.Helpers;
using WebApiForHikka.Application.SeoAdditions;
using WebApiForHikka.Application.WithSeoAddition.Periods;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.Dtos.Dto.WithSeoAddition.Periods;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;

public class PeriodController(
    IPeriodService crudService,
    ISeoAdditionService seoAdditionService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor)
    : CrudControllerForModelWithSeoAddition<
        GetPeriodDto,
        UpdatePeriodDto,
        CreatePeriodDto,
        IPeriodService,
        Period
    >(crudService, seoAdditionService, mapper, httpContextAccessor);