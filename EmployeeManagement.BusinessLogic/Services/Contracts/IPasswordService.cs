using EmployeeManagement.Models.Entities;

namespace EmployeeManagement.BusinessLogic.Services.Contracts;

public interface IPasswordService
{
    string HashPassword(User user, string password);

    bool VerifyPassword(User user, string password, out bool needsRehash);

    void ValidatePasswordComplexity(string password);

    string GenerateTemporaryPassword();
}
