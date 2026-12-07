using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Common;

public abstract class LookupQueryParametersBase
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    [StringLength(256, ErrorMessage = "Search term cannot exceed 256 characters.")]
    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be greater than or equal to 1.")]
    public int PageNumber { get; set; } = DefaultPageNumber;

    [Range(1, MaxPageSize, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = DefaultPageSize;
}
