using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Employees;

public abstract class EmployeeRequestBase : IValidatableObject
{
    [Required(ErrorMessage = "Employee code is required.")]
    [StringLength(20, ErrorMessage = "Employee code cannot exceed 20 characters.")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Work email is required.")]
    [StringLength(256, ErrorMessage = "Work email cannot exceed 256 characters.")]
    [EmailAddress(ErrorMessage = "Work email format is invalid.")]
    public string WorkEmail { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    public string? PhoneNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Date of joining is required.")]
    public DateTime? DateOfJoining { get; set; }

    [Required(ErrorMessage = "DepartmentId is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId must be a valid positive ID.")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "DesignationId is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "DesignationId must be a valid positive ID.")]
    public int? DesignationId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ManagerId must be a valid positive ID.")]
    public int? ManagerId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!DateOfBirth.HasValue)
        {
            yield break;
        }

        var dob = DateOfBirth.Value.Date;

        if (dob >= DateTime.UtcNow.Date)
        {
            yield return new ValidationResult(
                "Date of birth must be earlier than today.",
                new[] { nameof(DateOfBirth) });
        }

        if (DateOfJoining.HasValue && dob >= DateOfJoining.Value.Date)
        {
            yield return new ValidationResult(
                "Date of birth must be earlier than date of joining.",
                new[] { nameof(DateOfBirth), nameof(DateOfJoining) });
        }
    }
}
