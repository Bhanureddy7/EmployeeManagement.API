using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Users;

public class UserQueryParametersDto : IValidatableObject
{
    public const string DefaultSortBy = "username";
    public const string DefaultSortOrder = "asc";

    public static readonly IReadOnlyList<string> AllowedSortFields =
    [
        "username",
        "email",
        "isActive",
        "lastLoginAt",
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

    [StringLength(256, ErrorMessage = "Search term cannot exceed 256 characters.")]
    public string? Search { get; set; }

    [StringLength(50, ErrorMessage = "Role filter cannot exceed 50 characters.")]
    public string? Role { get; set; }

    public bool? IsActive { get; set; }

    [StringLength(50, ErrorMessage = "SortBy cannot exceed 50 characters.")]
    public string? SortBy { get; set; }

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
