using HospitalManagement.Domain.Patients.Aggregates;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Patients;

internal sealed class PatientConfiguration
    : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        // Scalar reference to UserAccount.
        // No navigation property exists in the Domain model.

        builder.Property(p => p.UserAccountId)
            .IsRequired()
            .HasColumnName("UserAccountId");

        builder.Property(p => p.RegisteredAt)
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .IsRequired();

        // Patient Demographics

        builder.OwnsOne(p => p.Demographics, demographics =>
        {
            demographics.Property(d => d.FirstName)
                .HasColumnName("Demographics_FirstName")
                .HasMaxLength(100)
                .IsRequired();

            demographics.Property(d => d.LastName)
                .HasColumnName("Demographics_LastName")
                .HasMaxLength(100)
                .IsRequired();

            demographics.Property(d => d.DateOfBirth)
                .HasColumnName("Demographics_DateOfBirth")
                .HasColumnType("date")
                .IsRequired();

            // Derived properties should not be persisted.

            demographics.Ignore(d => d.FullName);

            demographics.Ignore(d => d.Age);
        });

        // Patient Contact Information

        builder.OwnsOne(p => p.ContactInformation, contact =>
        {
            // Contact Email

            contact.Property(c => c.Email)
                .HasConversion(ValueObjectConverters.EmailAddress)
                .HasColumnName("ContactEmail")
                .HasMaxLength(254)
                .IsRequired();

            // Contact Phone Number

            contact.Property(c => c.PhoneNumber)
                .HasConversion(ValueObjectConverters.PhoneNumber)
                .HasColumnName("ContactPhone")
                .HasMaxLength(20)
                .IsRequired();

            // Optional Address

            contact.Property(c => c.Address)
                .HasConversion(ValueObjectConverters.Address)
                .HasColumnName("ContactAddress")
                .HasColumnType("text")
                .IsRequired(false);
        });

        // Optional Emergency Contact

        builder.OwnsOne(p => p.EmergencyContact, emergency =>
        {
            emergency.Property(e => e.Name)
                .HasColumnName("EmergencyContact_Name")
                .HasMaxLength(100)
                .IsRequired(false);

            emergency.Property(e => e.Relationship)
                .HasColumnName("EmergencyContact_Relationship")
                .HasMaxLength(50)
                .IsRequired(false);

            emergency.Property(e => e.PhoneNumber)
                .HasConversion(ValueObjectConverters.PhoneNumber)
                .HasColumnName("EmergencyContactPhone")
                .HasMaxLength(20)
                .IsRequired(false);
        });

        // EmergencyContact itself is optional.

        builder.Navigation(p => p.EmergencyContact)
            .IsRequired(false);

        // Index on UserAccountId

        builder.HasIndex(p => p.UserAccountId)
            .HasDatabaseName("IX_Patients_UserAccountId");
    }
}
