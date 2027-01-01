using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TypeGen.Core.TypeAnnotations;
using WebApiForHikka.Constants.Shared;

namespace WebApiForHikka.Dtos.Dto.SharedDtos;

[ExportTsInterface]
public class FilterPaginationDto
{
    [DefaultValue(SharedNumberConstatnts.DefaultPageToStartWith)]
    [Range(SharedNumberConstatnts.MinPageNumber, int.MaxValue)]
    [Required]
    public int PageNumber { get; set; } = SharedNumberConstatnts.DefaultPageToStartWith;

    [DefaultValue(SharedNumberConstatnts.DefaultItemsInOnePage)]
    [Range(SharedNumberConstatnts.MinPageSize, SharedNumberConstatnts.MaxPageSize)]
    [Required]
    public int PageSize { get; set; } = SharedNumberConstatnts.DefaultItemsInOnePage;


    [MaxLength(20)]
    public IEnumerable<IEnumerable<FilterDto>> Filters { get; set; } = [];


    [MaxLength(10)]
    public IEnumerable<SortDto> Sorts { get; set; } = [];
}