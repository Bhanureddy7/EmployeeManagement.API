using EmployeeManagement.Models.DTOs.Attendance;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Departments;
using EmployeeManagement.Models.DTOs.Designations;
using EmployeeManagement.Models.DTOs.Employees;
using EmployeeManagement.Models.DTOs.Leaves;
using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.API.Mappings;

public static class MappingExtensions
{
    public static Employee ToEntity(this CreateEmployeeRequestDto dto)
        => MapToEmployee(dto, dto.Status);

    public static Employee ToEntity(this UpdateEmployeeRequestDto dto)
        => MapToEmployee(dto, dto.Status ?? 0);

    public static EmployeeResponseDto ToResponseDto(this Employee employee)
    {
        return new EmployeeResponseDto
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            WorkEmail = employee.WorkEmail,
            PhoneNumber = employee.PhoneNumber,
            DateOfBirth = employee.DateOfBirth,
            DateOfJoining = employee.DateOfJoining,
            Status = employee.Status,
            DepartmentId = employee.DepartmentId,
            DepartmentName = employee.Department?.Name,
            DesignationId = employee.DesignationId,
            DesignationTitle = employee.Designation?.Title,
            ManagerId = employee.ManagerId,
            ManagerName = employee.Manager is null
                ? null
                : $"{employee.Manager.FirstName} {employee.Manager.LastName}",
            CreatedAt = employee.CreatedAt,
            UpdatedAt = employee.UpdatedAt
        };
    }

    public static Department ToEntity(this CreateDepartmentRequestDto dto)
    {
        return new Department
        {
            Name = dto.Name,
            Code = dto.Code,
            Description = dto.Description,
            IsActive = dto.IsActive
        };
    }

    public static Department ToEntity(this UpdateDepartmentRequestDto dto)
    {
        return new Department
        {
            Name = dto.Name,
            Code = dto.Code,
            Description = dto.Description,
            IsActive = dto.IsActive ?? false
        };
    }

    public static DepartmentResponseDto ToResponseDto(this Department department)
    {
        return new DepartmentResponseDto
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            Description = department.Description,
            IsActive = department.IsActive,
            CreatedAt = department.CreatedAt,
            UpdatedAt = department.UpdatedAt
        };
    }

    public static Designation ToEntity(this CreateDesignationRequestDto dto)
    {
        return new Designation
        {
            Title = dto.Title,
            Code = dto.Code,
            Level = dto.Level ?? 0,
            Description = dto.Description,
            IsActive = dto.IsActive
        };
    }

    public static Designation ToEntity(this UpdateDesignationRequestDto dto)
    {
        return new Designation
        {
            Title = dto.Title,
            Code = dto.Code,
            Level = dto.Level ?? 0,
            Description = dto.Description,
            IsActive = dto.IsActive ?? false
        };
    }

    public static DesignationResponseDto ToResponseDto(this Designation designation)
    {
        return new DesignationResponseDto
        {
            Id = designation.Id,
            Title = designation.Title,
            Code = designation.Code,
            Level = designation.Level,
            Description = designation.Description,
            IsActive = designation.IsActive,
            CreatedAt = designation.CreatedAt,
            UpdatedAt = designation.UpdatedAt
        };
    }

    public static LeaveRequestResponseDto ToResponseDto(this LeaveRequest leaveRequest)
    {
        var employee = leaveRequest.Employee;

        return new LeaveRequestResponseDto
        {
            Id = leaveRequest.Id,
            EmployeeId = leaveRequest.EmployeeId,
            EmployeeCode = employee?.EmployeeCode ?? string.Empty,
            EmployeeName = employee is null ? string.Empty : $"{employee.FirstName} {employee.LastName}".Trim(),
            DepartmentName = employee?.Department?.Name ?? string.Empty,
            DesignationTitle = employee?.Designation?.Title ?? string.Empty,
            LeaveType = leaveRequest.LeaveType,
            StartDate = leaveRequest.StartDate,
            EndDate = leaveRequest.EndDate,
            TotalDays = leaveRequest.TotalDays,
            Reason = leaveRequest.Reason,
            Status = leaveRequest.Status,
            AppliedAt = leaveRequest.AppliedAt,
            ReviewedBy = leaveRequest.ReviewedBy,
            ReviewerName = leaveRequest.Reviewer?.Username,
            ReviewedAt = leaveRequest.ReviewedAt,
            ReviewerComments = leaveRequest.ReviewerComments
        };
    }

    public static AttendanceResponseDto ToResponseDto(this Attendance attendance)
    {
        ArgumentNullException.ThrowIfNull(attendance);

        var employee = attendance.Employee;

        return new AttendanceResponseDto
        {
            Id = attendance.Id,
            EmployeeId = attendance.EmployeeId,
            EmployeeCode = employee?.EmployeeCode ?? string.Empty,
            EmployeeName = employee is null ? string.Empty : $"{employee.FirstName} {employee.LastName}".Trim(),
            DepartmentName = employee?.Department?.Name ?? string.Empty,
            DesignationTitle = employee?.Designation?.Title ?? string.Empty,
            AttendanceDate = attendance.AttendanceDate,
            CheckInAt = attendance.CheckInAt,
            CheckOutAt = attendance.CheckOutAt,
            TotalWorkingMinutes = attendance.TotalWorkingMinutes,
            Status = attendance.Status,
            Remarks = attendance.Remarks,
            CreatedAt = attendance.CreatedAt,
            UpdatedAt = attendance.UpdatedAt
        };
    }

    public static PagedResult<AttendanceResponseDto> ToResponseDto(this PagedResult<Attendance> pagedAttendance)
    {
        ArgumentNullException.ThrowIfNull(pagedAttendance);

        return new PagedResult<AttendanceResponseDto>
        {
            Items = pagedAttendance.Items.Select(ToResponseDto).ToList(),
            PageNumber = pagedAttendance.PageNumber,
            PageSize = pagedAttendance.PageSize,
            TotalCount = pagedAttendance.TotalCount
        };
    }

    public static AttendanceSummaryDto ToSummaryDto(
        this (int Total, int Present, int HalfDay, int Absent, int MarkedPresentForDate) summary)
    {
        return new AttendanceSummaryDto
        {
            Total = summary.Total,
            Present = summary.Present,
            HalfDay = summary.HalfDay,
            Absent = summary.Absent,
            MarkedPresentForDate = summary.MarkedPresentForDate
        };
    }

    private static Employee MapToEmployee(EmployeeRequestBase dto, EmployeeStatus status)
    {
        return new Employee
        {
            EmployeeCode = dto.EmployeeCode,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            WorkEmail = dto.WorkEmail,
            PhoneNumber = dto.PhoneNumber,
            DateOfBirth = dto.DateOfBirth,
            DateOfJoining = dto.DateOfJoining ?? default,
            Status = status,
            DepartmentId = dto.DepartmentId ?? 0,
            DesignationId = dto.DesignationId ?? 0,
            ManagerId = dto.ManagerId
        };
    }
}
