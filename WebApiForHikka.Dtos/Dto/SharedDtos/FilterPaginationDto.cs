using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TypeGen.Core.TypeAnnotations;
using WebApiForHikka.Constants.Shared;

namespace WebApiForHikka.Dtos.Dto.SharedDtos;

[ExportTsInterface]
public class FilterPaginationDto : IValidatableObject
{
    public const int MaxFilterGroups = 20;
    public const int MaxFiltersPerGroup = 20;
    public const int MaxTotalFilters = 50;

    [DefaultValue(SharedNumberConstatnts.DefaultPageToStartWith)]
    [Range(SharedNumberConstatnts.MinPageNumber, int.MaxValue)]
    [Required]
    public int PageNumber { get; set; } = SharedNumberConstatnts.DefaultPageToStartWith;

    [DefaultValue(SharedNumberConstatnts.DefaultItemsInOnePage)]
    [Range(SharedNumberConstatnts.MinPageSize, SharedNumberConstatnts.MaxPageSize)]
    [Required]
    public int PageSize { get; set; } = SharedNumberConstatnts.DefaultItemsInOnePage;


    [MaxLength(MaxFilterGroups)]
    public IEnumerable<IEnumerable<FilterDto>> Filters { get; set; } = [];


    [MaxLength(10)]
    public IEnumerable<SortDto> Sorts { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Filters is null)
            yield break;

        var totalFilters = 0;
        var groupIndex = 0;

        foreach (var group in Filters)
        {
            if (group is not null)
            {
                var groupCount = group.Count();
                if (groupCount > MaxFiltersPerGroup)
                {
                    yield return new ValidationResult(
                        $"Filter group at index {groupIndex} cannot contain more than {MaxFiltersPerGroup} filters.",
                        [nameof(Filters)]);
                }

                totalFilters += groupCount;
            }

            groupIndex++;
        }

        if (totalFilters > MaxTotalFilters)
        {
            yield return new ValidationResult(
                $"Total number of filters across all groups cannot exceed {MaxTotalFilters}.",
                [nameof(Filters)]);
        }
    }
}