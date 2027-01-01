using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TypeGen.Core.TypeAnnotations;
using WebApiForHikka.Constants.Shared;
using WebApiForHikka.Domain;

namespace WebApiForHikka.Dtos.Dto.SharedDtos;

[ExportTsInterface]
public class FilterDto
{
    [DefaultValue("")]
    [TsDefaultValue("")]
    [StringLength(256)]
    public string SearchTerm { get; set; } = "";

    [DefaultValue(SharedStringConstants.IdName)]
    [TsDefaultValue(SharedStringConstants.IdName)]
    [StringLength(128)]
    public string Column { get; set; } = SharedStringConstants.IdName;

    [DefaultValue(FilterType.Strict)]
    public FilterType FilterType { get; set; } = FilterType.Strict;

    [DefaultValue(false)] public bool Negate { get; set; } = false;
}