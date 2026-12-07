using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.DataAccess.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees", t =>
        {
            t.HasCheckConstraint("CK_Employees_Status", "[Status] IN (1, 2, 3, 4)");
            t.HasCheckConstraint("CK_Employees_NoSelfManager", "[ManagerId] IS NULL OR [ManagerId] <> [Id]");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.EmployeeCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(e => e.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.WorkEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.PhoneNumber)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(e => e.DateOfBirth)
            .IsRequired(false)
            .HasColumnType("date");

        builder.Property(e => e.DateOfJoining)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(EmployeeStatus.Active)
            .HasSentinel((EmployeeStatus)0);

        builder.Property(e => e.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(e => e.DeletedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(e => e.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(e => e.UpdatedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.HasOne(e => e.Department)
            .WithMany()
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(e => e.Designation)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DesignationId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(e => e.Manager)
            .WithMany(m => m.DirectReports)
            .HasForeignKey(e => e.ManagerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(e => e.EmployeeCode)
            .IsUnique()
            .HasDatabaseName("UX_Employees_EmployeeCode");

        builder.HasIndex(e => e.WorkEmail)
            .IsUnique()
            .HasDatabaseName("UX_Employees_WorkEmail");

        builder.HasIndex(e => e.DepartmentId)
            .HasDatabaseName("IX_Employees_DepartmentId");

        builder.HasIndex(e => e.DesignationId)
            .HasDatabaseName("IX_Employees_DesignationId");

        builder.HasIndex(e => e.ManagerId)
            .HasDatabaseName("IX_Employees_ManagerId");

        builder.HasIndex(e => new { e.IsDeleted, e.Status })
            .HasDatabaseName("IX_Employees_IsDeleted_Status");

        builder.HasIndex(e => new { e.LastName, e.FirstName })
            .HasDatabaseName("IX_Employees_LastName_FirstName");

        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}
