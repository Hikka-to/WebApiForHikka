using Microsoft.AspNetCore.Mvc;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Dtos.Shared;

namespace WebApiForHikka.Dtos.Dto.WithoutSeoAddition.EmojiGroups;

[ModelMetadataType(typeof(EmojiGroup))]
public class UpdateEmojiGroupDto : ModelDto
{
    public required string Name { get; set; }
    public required string Slug { get; set; }
}