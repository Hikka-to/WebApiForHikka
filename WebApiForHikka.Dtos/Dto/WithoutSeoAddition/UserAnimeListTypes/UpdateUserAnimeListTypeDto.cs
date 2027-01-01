using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Shared;

namespace WebApiForHikka.Dtos.Dto.WithoutSeoAddition.UserAnimeListTypes;

[ModelMetadataType(typeof(UserAnimeListType))]
public class UpdateUserAnimeListTypeDto : ModelDto
{
    public required string Slug { get; set; }

    public required string Name { get; set; }
}