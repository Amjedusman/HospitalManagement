using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.HealthcareProfessionals.Doctors;

internal sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.UserAccountId).IsRequired().HasColumnName("UserAccountId");
        builder.Property(d => d.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(d => d.LastName).IsRequired().HasMaxLength(100);
        builder.Property(d => d.Department).IsRequired().HasMaxLength(Doctor.DepartmentMaxLength);
        builder.Property(d => d.CreatedAt).IsRequired();

        // These value objects have no domain identity; EF uses a surrogate shadow key.
        builder.OwnsMany(d => d.Specialties, specialty =>
        {
            specialty.ToTable("DoctorSpecialties");
            specialty.Property("Id").ValueGeneratedOnAdd();
            specialty.HasKey("Id");
            specialty.WithOwner().HasForeignKey("DoctorId");
            specialty.Property(s => s.Name).HasColumnName("Name").HasMaxLength(100).IsRequired();
            specialty.Property(s => s.Description).HasColumnName("Description");
        });

        builder.OwnsMany(d => d.Qualifications, qualification =>
        {
            qualification.ToTable("DoctorQualifications");
            qualification.Property("Id").ValueGeneratedOnAdd();
            qualification.HasKey("Id");
            qualification.WithOwner().HasForeignKey("DoctorId");
            qualification.Property(q => q.Title).HasColumnName("Title").HasMaxLength(150).IsRequired();
            qualification.Property(q => q.Institution).HasColumnName("Institution").HasMaxLength(150).IsRequired();
            qualification.Property(q => q.YearObtained).HasColumnName("YearObtained").IsRequired();
        });

        builder.Navigation(d => d.Specialties).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(d => d.Qualifications).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(d => d.UserAccountId).HasDatabaseName("IX_Doctors_UserAccountId");
    }
}
