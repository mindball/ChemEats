using Domain.Entities;
using Domain.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Domain.Configurations;

public class EmployeeObligationIdentifierConfiguration : IEntityTypeConfiguration<EmployeeObligationIdentifier>
{
    public void Configure(EntityTypeBuilder<EmployeeObligationIdentifier> builder)
    {
        builder.ToTable("EmployeeOblIdentifiers");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnType("VARCHAR(36)")
            .ValueGeneratedNever();

        builder.Property(i => i.UserId)
            .IsRequired();

        builder.Property(i => i.ObligationTypeId)
            .HasColumnType("VARCHAR(36)")
            .IsRequired();

        builder.Property(i => i.Value)
            .HasMaxLength(EmployeeObligationIdentifier.ValueMaxLength)
            .IsRequired();

        builder.Property(i => i.Label)
            .HasMaxLength(EmployeeObligationIdentifier.LabelMaxLength)
            .IsRequired(false);

        builder.Property(i => i.CreatedAt)
            .HasColumnType("TIMESTAMP")
            .IsRequired();

        // Explicit names: Firebird truncates identifiers longer than 31 characters.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(i => i.UserId)
            .HasConstraintName("FK_EmpOblId_Users")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ObligationType>()
            .WithMany()
            .HasForeignKey(i => i.ObligationTypeId)
            .HasConstraintName("FK_EmpOblId_OblTypes")
            .OnDelete(DeleteBehavior.Restrict);

        // A value (e.g. a GSM number) belongs to at most one employee per expense type.
        builder.HasIndex(i => new { i.ObligationTypeId, i.Value })
            .IsUnique()
            .HasDatabaseName("UX_EmpOblId_TypeValue");

        builder.HasIndex(i => i.UserId)
            .HasDatabaseName("IX_EmpOblId_UserId");
    }
}
