using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.DataAccess.Configurations;

public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.ToTable("Attendances", t =>
        {
            t.HasCheckConstraint("CK_Attendances_Status", "[Status] IN (1, 2, 3)");
            t.HasCheckConstraint(
                "CK_Attendances_TotalWorkingMinutes",
                "[TotalWorkingMinutes] IS NULL OR [TotalWorkingMinutes] >= 0");
            t.HasCheckConstraint(
                "CK_Attendances_CheckOutAfterCheckIn",
                "[CheckOutAt] IS NULL OR [CheckInAt] IS NULL OR [CheckOutAt] > [CheckInAt]");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.AttendanceDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(a => a.CheckInAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(a => a.CheckOutAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(a => a.TotalWorkingMinutes)
            .IsRequired(false);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(AttendanceStatus.Present)
            .HasSentinel((AttendanceStatus)0);

        builder.Property(a => a.Remarks)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(a => a.RowVersion)
            .IsRowVersion();

        builder.Property(a => a.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(a => a.UpdatedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.HasOne(a => a.Employee)
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(a => new { a.EmployeeId, a.AttendanceDate })
            .IsUnique()
            .HasDatabaseName("UX_Attendances_EmployeeId_AttendanceDate");

        builder.HasIndex(a => a.AttendanceDate)
            .HasDatabaseName("IX_Attendances_AttendanceDate");

        builder.HasIndex(a => a.Status)
            .HasDatabaseName("IX_Attendances_Status");
    }
}
