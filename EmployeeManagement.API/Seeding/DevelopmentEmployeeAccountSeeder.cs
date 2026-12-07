using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Seeding;

public static class DevelopmentEmployeeAccountSeeder
{
    public const string EmployeeRoleName = "Employee";
    public const string DefaultTestUsername = "employee.test";
    public const string DefaultTestEmail = "employee.test@example.com";
    public const string DefaultTemporaryPassword = "Employee@123!";

    public static async Task SeedEmployeeTestUserAsync(
        IServiceProvider services,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();

        var employeeRole = await context.Roles
            .FirstOrDefaultAsync(r => r.Name == EmployeeRoleName, cancellationToken);

        if (employeeRole is null)
        {
            employeeRole = new Role
            {
                Name = EmployeeRoleName,
                Description = "Self-service employee access"
            };

            await context.Roles.AddAsync(employeeRole, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        // Reuse any existing active Employee-role account linked to an active employee.
        var existingEmployeeAccount = await context.Users
            .AsNoTracking()
            .Where(u =>
                u.IsActive &&
                u.EmployeeId != null &&
                u.UserRoles.Any(ur => ur.RoleId == employeeRole.Id) &&
                context.Employees.Any(e =>
                    !e.IsDeleted &&
                    e.Id == u.EmployeeId &&
                    e.Status == EmployeeStatus.Active))
            .Select(u => new { u.Username, u.EmployeeId })
            .FirstOrDefaultAsync(cancellationToken);

        if (existingEmployeeAccount is not null)
        {
            logger.LogInformation(
                "Development Employee test user '{Username}' (EmployeeId: {EmployeeId}) is already configured.",
                existingEmployeeAccount.Username,
                existingEmployeeAccount.EmployeeId);
            return;
        }

        // Select an active employee that is not yet linked to any user account.
        var targetEmployee = await context.Employees
            .AsNoTracking()
            .Where(e =>
                !e.IsDeleted &&
                e.Status == EmployeeStatus.Active &&
                !context.Users.Any(u => u.EmployeeId == e.Id))
            .OrderBy(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (targetEmployee is null)
        {
            logger.LogWarning(
                "No unlinked active Employee record was available to create a development Employee test user.");
            return;
        }

        var usernameAlreadyTaken = await context.Users
            .AnyAsync(
                u => u.Username == DefaultTestUsername || u.Email == DefaultTestEmail,
                cancellationToken);

        var username = usernameAlreadyTaken
            ? $"{DefaultTestUsername}.{targetEmployee.Id}"
            : DefaultTestUsername;

        var email = usernameAlreadyTaken
            ? $"employee.test.{targetEmployee.Id}@example.com"
            : DefaultTestEmail;

        var testUser = new User
        {
            Username = username,
            Email = email,
            EmployeeId = targetEmployee.Id,
            IsActive = true
        };

        testUser.PasswordHash = passwordService.HashPassword(testUser, DefaultTemporaryPassword);

        testUser.UserRoles.Add(new UserRole
        {
            RoleId = employeeRole.Id
        });

        await context.Users.AddAsync(testUser, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded development Employee test user '{Username}' linked to {FirstName} {LastName} (ID: {EmployeeId}).",
            testUser.Username,
            targetEmployee.FirstName,
            targetEmployee.LastName,
            targetEmployee.Id);
    }
}
