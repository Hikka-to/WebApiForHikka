using TypeGen.Core.TypeAnnotations;

namespace WebApiForHikka.Dtos.Dto.Authorization;

[ExportTsInterface]
public record JwtTokenContentDto
{
    public required string? Email { get; init; }
    public required string? Id { get; init; }
    public required string? Role { get; init; }
}