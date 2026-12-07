using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Leaves;

public class ApplyLeaveRequestDto : IValidatableObject
{
    [Required(ErrorMessage = "Leave type is required.")]
    [EnumDataType(typeof(LeaveType), ErrorMessage = "Invalid leave type value.")]
    public LeaveType? LeaveType { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    public DateTime? StartDate { get; set; }

    [Required(ErrorMessage = "End date is required.")]
    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(1000, ErrorMessage = "Reason cannot exceed 1000 characters.")]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value.Date < StartDate.Value.Date)
        {
            yield return new ValidationResult(
                "End date cannot be earlier than start date.",
                new[] { nameof(EndDate) });
        }

        if (string.IsNullOrWhiteSpace(Reason))
        {
            yield return new ValidationResult(
                "Reason is required.",
                new[] { nameof(Reason) });
        }
    }
}
