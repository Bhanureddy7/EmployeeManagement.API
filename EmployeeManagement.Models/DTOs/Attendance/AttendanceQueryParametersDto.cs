using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Attendance;

public class AttendanceQueryParametersDto : IValidatableObject
{
    public const string DefaultSortBy = "attendanceDate";
    public const string DefaultSortDirection = "desc";

    public static readonly IReadOnlyList<string> AllowedSortFields =
    [
        "attendanceDate",
        "checkInAt",
        "checkOutAt",
        "totalWorkingMinutes",
        "status",
        "createdAt",
        "employeeCode"
    ];

    public static readonly IReadOnlyList<string> AllowedSortDirections =
    [
        "asc",
        "desc"
    ];

    [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be greater than or equal to 1.")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;

    [EnumDataType(typeof(AttendanceStatus), ErrorMessage = "Invalid attendance status value.")]
    public AttendanceStatus? Status { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId must be a valid positive ID.")]
    public int? DepartmentId { get; set; }

    [StringLength(256, ErrorMessage = "Search term cannot exceed 256 characters.")]
    public string? Search { get; set; }

    /// <summary>
    /// Field to sort by: attendanceDate (default), checkInAt, checkOutAt, totalWorkingMinutes, status, createdAt, or employeeCode.
    /// </summary>
    [StringLength(50, ErrorMessage = "SortBy cannot exceed 50 characters.")]
    public string? SortBy { get; set; }

    /// <summary>
    /// Sort direction: asc or desc (default).
    /// </summary>
    [StringLength(10, ErrorMessage = "SortDirection cannot exceed 10 characters.")]
    public string? SortDirection { get; set; }

    public static bool IsValidSortBy(string? sortBy) =>
        string.IsNullOrWhiteSpace(sortBy) ||
        AllowedSortFields.Contains(sortBy.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool IsValidSortDirection(string? sortDirection) =>
        string.IsNullOrWhiteSpace(sortDirection) ||
        AllowedSortDirections.Contains(sortDirection.Trim(), StringComparer.OrdinalIgnoreCase);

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

        if (!IsValidSortDirection(SortDirection))
        {
            yield return new ValidationResult(
                $"SortDirection must be one of the following values: {string.Join(", ", AllowedSortDirections)}.",
                new[] { nameof(SortDirection) });
        }
    }
}
