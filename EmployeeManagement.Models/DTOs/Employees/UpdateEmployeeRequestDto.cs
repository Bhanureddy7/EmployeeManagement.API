using System.ComponentModel.DataAnnotations;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Employees;

public class UpdateEmployeeRequestDto : EmployeeRequestBase
{
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(EmployeeStatus), ErrorMessage = "Invalid employee status value.")]
    public EmployeeStatus? Status { get; set; }
}
