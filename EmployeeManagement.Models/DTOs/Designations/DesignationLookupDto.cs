namespace EmployeeManagement.Models.DTOs.Designations;

public class DesignationLookupDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool IsActive { get; set; } = true;
}
