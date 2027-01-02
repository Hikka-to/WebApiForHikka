using WebApiForHikka.WebApi.Helpers;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Application.Relation.UserAnimeLists;
using WebApiForHikka.Application.Relation.UserAnimeListTypes;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Dtos.Dto.Relation.UserAnimeLists;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.Relation;

public class UserAnimeListController(
    IUserAnimeListRelationService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUserAnimeListTypeService userAnimeListTypeService,
    IUserService userService,
    IAnimeService animeService)
    : CrudController<
        GetUserAnimeListDto,
        UpdateUserAnimeListDto,
        CreateUserAnimeListDto,
        IUserAnimeListRelationService,
        UserAnimeList
    >(crudService, mapper, httpContextAccessor)
{
    public override async Task<IActionResult> Create([FromBody] CreateUserAnimeListDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<UserAnimeList>(dto);

        model.UserAnimeListType = (await userAnimeListTypeService.GetAsync(dto.UserAnimeListTypeId, cancellationToken))!;
        model.First = (await userService.GetAsync(dto.UserId, cancellationToken))!;
        model.Second = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        var createdId = await CrudService.CreateAsync(model, cancellationToken);

        return Ok(new CreateResponseDto { Id = createdId });
    }

    public override async Task<IActionResult> Put([FromBody] UpdateUserAnimeListDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequestForUpdateEndPoint(new ThingsToValidateForUpdate
        {
            UpdateDto = dto
        });
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<UserAnimeList>(dto);

        model.UserAnimeListType = (await userAnimeListTypeService.GetAsync(dto.UserAnimeListTypeId, cancellationToken))!;
        model.First = (await userService.GetAsync(dto.UserId, cancellationToken))!;
        model.Second = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        await CrudService.UpdateAsync(model, cancellationToken);

        return NoContent();
    }
}