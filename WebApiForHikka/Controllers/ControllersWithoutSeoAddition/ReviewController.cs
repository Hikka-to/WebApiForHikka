using WebApiForHikka.WebApi.Helpers;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Application.Relation.AnimeRatings;
using WebApiForHikka.Application.WithoutSeoAddition.Reviews;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.Reviews;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

public class ReviewController(
    IReviewService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IAnimeRatingRelationService animeRatingService
)
    : CrudController
        <GetReviewDto, UpdateReviewDto, CreateReviewDto, IReviewService, Review>(crudService, mapper,
            httpContextAccessor)
{
    public override async Task<IActionResult> Create([FromBody] CreateReviewDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<Review>(dto);

        model.AnimeRating = (await animeRatingService.GetAsync(dto.AnimeRatingId, cancellationToken))!;

        var createdId = await CrudService.CreateAsync(model, cancellationToken);

        return Ok(new CreateResponseDto { Id = createdId });
    }

    public override async Task<IActionResult> Put([FromBody] UpdateReviewDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequestForUpdateEndPoint(new ThingsToValidateForUpdate
        {
            UpdateDto = dto
        });
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<Review>(dto);

        model.AnimeRating = (await animeRatingService.GetAsync(dto.AnimeRatingId, cancellationToken))!;

        await CrudService.UpdateAsync(model, cancellationToken);

        return NoContent();
    }
}