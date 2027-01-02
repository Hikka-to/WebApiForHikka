using WebApiForHikka.WebApi.Helpers;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Application.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Application.WithoutSeoAddition.Reviews;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.ReviewLikes;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

public class ReviewLikeController(
    IReviewLikeService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IReviewService reviewService,
    IUserService userService
)
    : CrudController
        <GetReviewLikeDto, UpdateReviewLikeDto, CreateReviewLikeDto, IReviewLikeService, ReviewLike>(crudService,
            mapper,
            httpContextAccessor)
{
    public override async Task<IActionResult> Create([FromBody] CreateReviewLikeDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<ReviewLike>(dto);

        model.Review = (await reviewService.GetAsync(dto.ReviewId, cancellationToken))!;
        model.User = (await userService.GetAsync(dto.UserId, cancellationToken))!;

        var createdId = await CrudService.CreateAsync(model, cancellationToken);

        return Ok(new CreateResponseDto { Id = createdId });
    }

    public override async Task<IActionResult> Put([FromBody] UpdateReviewLikeDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequestForUpdateEndPoint(new ThingsToValidateForUpdate
        {
            UpdateDto = dto
        });
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<ReviewLike>(dto);

        model.Review = (await reviewService.GetAsync(dto.ReviewId, cancellationToken))!;
        model.User = (await userService.GetAsync(dto.UserId, cancellationToken))!;

        await CrudService.UpdateAsync(model, cancellationToken);

        return NoContent();
    }
}