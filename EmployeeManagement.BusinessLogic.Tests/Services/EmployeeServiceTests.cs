using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Repositories.Contracts;
using EmployeeManagement.BusinessLogic.Services.Implementations;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Moq;

namespace EmployeeManagement.BusinessLogic.Tests.Services;

public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _employeeRepositoryMock = new();
    private readonly Mock<IDepartmentRepository> _departmentRepositoryMock = new();
    private readonly Mock<IDesignationRepository> _designationRepositoryMock = new();
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly EmployeeService _sut;

    public EmployeeServiceTests()
    {
        _sut = new EmployeeService(
            _employeeRepositoryMock.Object,
            _departmentRepositoryMock.Object,
            _designationRepositoryMock.Object,
            _userRepositoryMock.Object);
    }

    private static Employee CreateValidEmployee(int id = 1) => new()
    {
        Id = id,
        EmployeeCode = "EMP-001",
        FirstName = "Jane",
        LastName = "Doe",
        WorkEmail = "jane.doe@example.com",
        DateOfJoining = DateTime.UtcNow.Date.AddDays(-10),
        Status = EmployeeStatus.Active,
        DepartmentId = 1,
        DesignationId = 1,
        ManagerId = null
    };

    private void SetupActiveDepartmentAndDesignation()
    {
        _departmentRepositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG", IsActive = true });

        _designationRepositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Designation { Id = 1, Title = "Developer", Level = 2, IsActive = true });
    }

    [Fact]
    public async Task GetEmployeeByIdAsync_WhenEmployeeExists_ReturnsEmployee()
    {
        var expected = CreateValidEmployee(42);
        _employeeRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await _sut.GetEmployeeByIdAsync(42);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task GetEmployeeByIdAsync_WhenEmployeeDoesNotExist_ThrowsNotFoundException()
    {
        _employeeRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Employee?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetEmployeeByIdAsync(999));
    }

    [Fact]
    public async Task GetEmployeeByIdAsync_Scoped_WhenUnauthorizedUser_ThrowsNotFoundException()
    {
        var targetEmployee = CreateValidEmployee(10);
        targetEmployee.ManagerId = 5;

        _employeeRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetEmployee);

        _userRepositoryMock
            .Setup(r => r.GetActiveByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = 7, EmployeeId = 99, IsActive = true });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetEmployeeByIdAsync(10, userId: 7, hasCompanyWideAccess: false, includeDirectReports: false));
    }

    [Fact]
    public async Task GetEmployeeByIdAsync_Scoped_WhenSelfAccess_ReturnsEmployee()
    {
        var targetEmployee = CreateValidEmployee(10);

        _employeeRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetEmployee);

        _userRepositoryMock
            .Setup(r => r.GetActiveByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = 7, EmployeeId = 10, IsActive = true });

        var result = await _sut.GetEmployeeByIdAsync(10, userId: 7, hasCompanyWideAccess: false, includeDirectReports: false);

        Assert.Same(targetEmployee, result);
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenEmployeeCodeIsEmpty_ThrowsBadRequestException()
    {
        SetupActiveDepartmentAndDesignation();
        var employee = CreateValidEmployee();
        employee.EmployeeCode = string.Empty;

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateEmployeeAsync(employee));
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenEmployeeCodeAlreadyExists_ThrowsConflictException()
    {
        SetupActiveDepartmentAndDesignation();
        var employee = CreateValidEmployee();
        _employeeRepositoryMock
            .Setup(r => r.ExistsByEmployeeCodeIncludingDeletedAsync("EMP-001", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateEmployeeAsync(employee));
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenWorkEmailAlreadyExists_ThrowsConflictException()
    {
        SetupActiveDepartmentAndDesignation();
        var employee = CreateValidEmployee();
        _employeeRepositoryMock
            .Setup(r => r.ExistsByEmployeeCodeIncludingDeletedAsync("EMP-001", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _employeeRepositoryMock
            .Setup(r => r.ExistsByWorkEmailIncludingDeletedAsync("jane.doe@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateEmployeeAsync(employee));
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenDepartmentInactive_ThrowsBadRequestException()
    {
        var employee = CreateValidEmployee();
        _departmentRepositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Department { Id = 1, Name = "Engineering", Code = "ENG", IsActive = false });

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateEmployeeAsync(employee));
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenValid_AddsEmployeeAndSaves()
    {
        SetupActiveDepartmentAndDesignation();
        var employee = CreateValidEmployee(0);
        var created = CreateValidEmployee(15);

        _employeeRepositoryMock
            .Setup(r => r.ExistsByEmployeeCodeIncludingDeletedAsync("EMP-001", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _employeeRepositoryMock
            .Setup(r => r.ExistsByWorkEmailIncludingDeletedAsync("jane.doe@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _employeeRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
            .Callback<Employee, CancellationToken>((e, _) => e.Id = 15)
            .Returns(Task.CompletedTask);
        _employeeRepositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _employeeRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(15, It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var result = await _sut.CreateEmployeeAsync(employee);

        Assert.Equal(15, result.Id);
        _employeeRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()), Times.Once);
        _employeeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateEmployeeAsync_WhenSelfManager_ThrowsBadRequestException()
    {
        var existing = CreateValidEmployee(5);
        _employeeRepositoryMock
            .Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        SetupActiveDepartmentAndDesignation();
        var updated = CreateValidEmployee(5);
        updated.ManagerId = 5;

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.UpdateEmployeeAsync(5, updated));
    }

    [Fact]
    public async Task SoftDeleteEmployeeAsync_WhenNotFound_ThrowsNotFoundException()
    {
        _employeeRepositoryMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Employee?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.SoftDeleteEmployeeAsync(10));
    }

    [Fact]
    public async Task SoftDeleteEmployeeAsync_WhenValid_DeletesAndSaves()
    {
        var existing = CreateValidEmployee(10);
        _employeeRepositoryMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _employeeRepositoryMock
            .Setup(r => r.GetDirectReportsAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Employee>());
        _employeeRepositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _sut.SoftDeleteEmployeeAsync(10);

        _employeeRepositoryMock.Verify(r => r.Delete(existing), Times.Once);
        _employeeRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
