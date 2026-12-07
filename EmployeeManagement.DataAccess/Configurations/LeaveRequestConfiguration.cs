using EmployeeManagement.Models.Entities;
using EmployeeManagement.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.DataAccess.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable("LeaveRequests", t =>
        {
            t.HasCheckConstraint("CK_LeaveRequests_DateRange", "[EndDate] >= [StartDate]");
            t.HasCheckConstraint("CK_LeaveRequests_TotalDays", "[TotalDays] >= 1");
            t.HasCheckConstraint("CK_LeaveRequests_LeaveType", "[LeaveType] IN (1, 2, 3, 4, 5)");
            t.HasCheckConstraint("CK_LeaveRequests_Status", "[Status] IN (1, 2, 3, 4)");
        });

        builder.HasKey(lr => lr.Id);

        builder.Property(lr => lr.LeaveType)
            .IsRequired()
            .HasConversion<int>()
            .HasSentinel((LeaveType)0);

        builder.Property(lr => lr.StartDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(lr => lr.EndDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(lr => lr.TotalDays)
            .IsRequired();

        builder.Property(lr => lr.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(lr => lr.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(LeaveStatus.Pending)
            .HasSentinel((LeaveStatus)0);

        builder.Property(lr => lr.AppliedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(lr => lr.ReviewedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(lr => lr.ReviewerComments)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(lr => lr.RowVersion)
            .IsRowVersion();

        builder.Property(lr => lr.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(lr => lr.UpdatedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.HasOne(lr => lr.Employee)
            .WithMany()
            .HasForeignKey(lr => lr.EmployeeId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(lr => lr.Reviewer)
            .WithMany()
            .HasForeignKey(lr => lr.ReviewedBy)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(lr => new { lr.EmployeeId, lr.Status })
            .HasDatabaseName("IX_LeaveRequests_EmployeeId_Status");

        builder.HasIndex(lr => new { lr.Status, lr.AppliedAt })
            .HasDatabaseName("IX_LeaveRequests_Status_AppliedAt");

        builder.HasIndex(lr => new { lr.StartDate, lr.EndDate })
            .HasDatabaseName("IX_LeaveRequests_StartDate_EndDate");
    }
}
