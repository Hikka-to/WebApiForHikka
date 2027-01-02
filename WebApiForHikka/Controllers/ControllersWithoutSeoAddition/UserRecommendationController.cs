using WebApiForHikka.WebApi.Helpers;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserRecommendations;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

public class UserRecommendationController(
    IUserRecommendationService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUserService userService,
    IAnimeService animeService
)
    : CrudController
    <GetUserRecommendationDto, UpdateUserRecommendationDto, CreateUserRecommendationDto, IUserRecommendationService,
        UserRecommendation>(crudService, mapper,
        httpContextAccessor)
{
    public override async Task<IActionResult> Create([FromBody] CreateUserRecommendationDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<UserRecommendation>(dto);

        model.User = (await userService.GetAsync(dto.UserId, cancellationToken))!;
        model.Anime = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        var createdId = await CrudService.CreateAsync(model, cancellationToken);

        return Ok(new CreateResponseDto { Id = createdId });
    }

    public override async Task<IActionResult> Put([FromBody] UpdateUserRecommendationDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequestForUpdateEndPoint(new ThingsToValidateForUpdate
        {
            UpdateDto = dto
        });
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<UserRecommendation>(dto);

        model.User = (await userService.GetAsync(dto.UserId, cancellationToken))!;
        model.Anime = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        await CrudService.UpdateAsync(model, cancellationToken);

        return NoContent();
    }
}