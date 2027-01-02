using WebApiForHikka.WebApi.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Application.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Application.WithSeoAddition.Animes;
using WebApiForHikka.Constants.Controllers;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Dto.SharedDtos;
using WebApiForHikka.Dtos.Dto.WithoutSeoAddition.AnimeBackdrops;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;

public class AnimeBackdropController(
    IAnimeBackdropService crudService,
    IHikkaMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IAnimeService animeService,
    IFileHelper fileHelper,
#pragma warning disable CS9113
    IColorHelper colorHelper,
#pragma warning restore CS9113
    ILinkFactory linkFactory
)
    : CrudController<
        GetAnimeBackdropDto,
        UpdateAnimeBackdropDto,
        CreateAnimeBackdropDto,
        IAnimeBackdropService,
        AnimeBackdrop
    >(crudService, mapper, httpContextAccessor)
{
    [AllowAnonymous]
    [HttpGet("downloadFile/{imageName}")]
    public IActionResult GetImage([FromRoute] string imageName)
    {
        try
        {
            var safePath = fileHelper.GetSafeFilePath(ControllerStringConstants.AnimeBackdropPath, imageName);

            return PhysicalFile(safePath, ControllerStringConstants.JsonImageReturnType, imageName,
                enableRangeProcessing: true);
        }
        catch (Exception ex) when (ex is ArgumentException or UnauthorizedAccessException)
        {
            return BadRequest("Invalid file name.");
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return NotFound();
        }
    }


    public override async Task<IActionResult> Create([FromForm] CreateAnimeBackdropDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<AnimeBackdrop>(dto);

        model.Anime = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        var uploaded = fileHelper.UploadImageWithMetadata(dto.Image, ControllerStringConstants.AnimeBackdropPath);

        model.Path = uploaded.FilePath;
        model.Colors = uploaded.Colors;
        model.Width = uploaded.Width;
        model.Height = uploaded.Height;

        var createdId = await CrudService.CreateAsync(model, cancellationToken);

        return Ok(new CreateResponseDto { Id = createdId });
    }

    public override async Task<IActionResult> Put([FromForm] UpdateAnimeBackdropDto dto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequestForUpdateEndPoint(new ThingsToValidateForUpdate
        {
            UpdateDto = dto
        });
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = Mapper.Map<AnimeBackdrop>(dto);

        model.Anime = (await animeService.GetAsync(dto.AnimeId, cancellationToken))!;

        var path = await CrudService.GetImagePathAsync(dto.Id);

        var uploaded = path == null
            ? fileHelper.UploadImageWithMetadata(dto.Image, ControllerStringConstants.AnimeBackdropPath)
            : fileHelper.OverrideImageWithMetadata(dto.Image, path);

        model.Path = uploaded.FilePath;
        model.Colors = uploaded.Colors;
        model.Width = uploaded.Width;
        model.Height = uploaded.Height;

        await CrudService.UpdateAsync(model, cancellationToken);

        return NoContent();
    }

    [AllowAnonymous]
    public override async Task<IActionResult> GetAll([FromBody] FilterPaginationDto paginationDto,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(
            new ThingsToValidateBase());

        CkeckIfColumnsAreInModel(paginationDto, errorEndPoint);

        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var filterPagination = Mapper.Map<FilterPagination>(paginationDto);

        var paginationCollection =
            await CrudService.GetAllAsync(filterPagination, cancellationToken);

        var models = Mapper.Map<List<GetAnimeBackdropDto>>(paginationCollection.Models);

        foreach (var item in models)
            item.ImageUrl =
                linkFactory.GetLinkForDownloadImage(Request, "downloadFile", "GetAll",
                    item.ImageUrl);


        return Ok(
            new ReturnPageDto<GetAnimeBackdropDto>
            {
                HowManyPages =
                    (int)Math.Ceiling(
                        (double)paginationCollection.Total / filterPagination.PageSize),
                Models = models,
                Total = paginationCollection.Total
            }
        );
    }


    [HttpDelete("{id:Guid}")]
    public override async Task<IActionResult> Delete([FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(
            new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model = await CrudService.GetAsync(id, cancellationToken);
        if (model is null)
            return NoContent();

        await CrudService.DeleteAsync(model.Id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:Guid}")]
    public override async Task<IActionResult> Get([FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var errorEndPoint = ValidateRequest(
            new ThingsToValidateBase());
        if (errorEndPoint.IsError) return errorEndPoint.GetError();

        var model =
            Mapper.Map<GetAnimeBackdropDto>(await CrudService.GetAsync(id, cancellationToken));

        if (model is null)
            return NotFound();


        model.ImageUrl =
            linkFactory.GetLinkForDownloadImage(Request, "downloadFile", "Get", model.ImageUrl);


        return Ok(model);
    }
}