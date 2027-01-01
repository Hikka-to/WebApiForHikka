using TypeGen.Core.TypeAnnotations;
using WebApiForHikka.Dtos.Shared;

namespace WebApiForHikka.Dtos.Dto.Users;

[ExportTsInterface]
public class GetPublicUserDto : ModelDto
{
    public string? UserName { get; set; }

    public string? Name { get; set; }

    public string? AvatarUrl { get; set; }

    public string? BackdropUrl { get; set; }

    public string? StatusText { get; set; }

    public required string StatusIcon { get; set; }
}
