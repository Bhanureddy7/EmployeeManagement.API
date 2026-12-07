using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Leaves;

public class LeaveQueryParametersDto : IValidatableObject
{
    public const string DefaultSortBy = "appliedAt";
    public const string DefaultSortOrder = "desc";

    public static readonly IReadOnlyList<string> AllowedSortFields =
    [
        "appliedAt",
        "startDate",
        "endDate",
        "totalDays",
        "status",
        "createdAt"
    ];

    public static readonly IReadOnlyList<string> AllowedSortOrders =
    [
        "asc",
        "desc"
    ];

    [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be greater than or equal to 1.")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;

    [EnumDataType(typeof(LeaveStatus), ErrorMessage = "Invalid leave status value.")]
    public LeaveStatus? Status { get; set; }

    [EnumDataType(typeof(LeaveType), ErrorMessage = "Invalid leave type value.")]
    public LeaveType? LeaveType { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId must be a valid positive ID.")]
    public int? DepartmentId { get; set; }

    [StringLength(256, ErrorMessage = "Search term cannot exceed 256 characters.")]
    public string? Search { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Field to sort by: appliedAt (default), startDate, endDate, totalDays, status, or createdAt.
    /// </summary>
    [StringLength(50, ErrorMessage = "SortBy cannot exceed 50 characters.")]
    public string? SortBy { get; set; }

    /// <summary>
    /// Sort direction: asc or desc (default).
    /// </summary>
    [StringLength(10, ErrorMessage = "SortOrder cannot exceed 10 characters.")]
    public string? SortOrder { get; set; }

    public static bool IsValidSortBy(string? sortBy) =>
        string.IsNullOrWhiteSpace(sortBy) ||
        AllowedSortFields.Contains(sortBy.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool IsValidSortOrder(string? sortOrder) =>
        string.IsNullOrWhiteSpace(sortOrder) ||
        AllowedSortOrders.Contains(sortOrder.Trim(), StringComparer.OrdinalIgnoreCase);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate.HasValue && ToDate.HasValue && ToDate.Value.Date < FromDate.Value.Date)
        {
            yield return new ValidationResult(
                "ToDate cannot be earlier than FromDate.",
                new[] { nameof(ToDate) });
        }

        if (!IsValidSortBy(SortBy))
        {
            yield return new ValidationResult(
                $"SortBy must be one of the following values: {string.Join(", ", AllowedSortFields)}.",
                new[] { nameof(SortBy) });
        }

        if (!IsValidSortOrder(SortOrder))
        {
            yield return new ValidationResult(
                $"SortOrder must be one of the following values: {string.Join(", ", AllowedSortOrders)}.",
                new[] { nameof(SortOrder) });
        }
    }
}
