using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeManagement.DataAccess.Configurations;

public class DesignationConfiguration : IEntityTypeConfiguration<Designation>
{
    public void Configure(EntityTypeBuilder<Designation> builder)
    {
        builder.ToTable("Designations", t =>
            t.HasCheckConstraint("CK_Designations_Level", "[Level] BETWEEN 1 AND 5"));

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Title)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(d => d.Level)
            .IsRequired();

        builder.Property(d => d.Description)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(d => d.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(d => d.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(d => d.UpdatedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.HasIndex(d => d.Title)
            .IsUnique()
            .HasDatabaseName("UX_Designations_Title");

        builder.HasIndex(d => d.Code)
            .IsUnique()
            .HasDatabaseName("UX_Designations_Code");

        builder.HasIndex(d => d.IsActive)
            .HasDatabaseName("IX_Designations_IsActive");
    }
}
