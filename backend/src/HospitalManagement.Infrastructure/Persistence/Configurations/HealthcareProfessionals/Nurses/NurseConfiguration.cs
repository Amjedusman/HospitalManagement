using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.HealthcareProfessionals.Nurses;

internal sealed class NurseConfiguration : IEntityTypeConfiguration<Nurse>
{
    public void Configure(EntityTypeBuilder<Nurse> builder)
    {
        builder.ToTable("Nurses");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();

        builder.Property(n => n.UserAccountId).IsRequired().HasColumnName("UserAccountId");
        builder.Property(n => n.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(n => n.LastName).IsRequired().HasMaxLength(100);
        builder.Property(n => n.CreatedAt).IsRequired();

        builder.OwnsMany(n => n.NursingSpecialties, specialty =>
        {
            specialty.ToTable("NurseSpecialties");
            specialty.Property("Id").ValueGeneratedOnAdd();
            specialty.HasKey("Id");
            specialty.WithOwner().HasForeignKey("NurseId");
            specialty.Property(s => s.Name).HasColumnName("Name").HasMaxLength(100).IsRequired();
            specialty.Property(s => s.Description).HasColumnName("Description");
        });

        builder.OwnsMany(n => n.Qualifications, qualification =>
        {
            qualification.ToTable("NurseQualifications");
            qualification.Property("Id").ValueGeneratedOnAdd();
            qualification.HasKey("Id");
            qualification.WithOwner().HasForeignKey("NurseId");
            qualification.Property(q => q.Title).HasColumnName("Title").HasMaxLength(150).IsRequired();
            qualification.Property(q => q.Institution).HasColumnName("Institution").HasMaxLength(150).IsRequired();
            qualification.Property(q => q.YearObtained).HasColumnName("YearObtained").IsRequired();
        });

        builder.Navigation(n => n.NursingSpecialties).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(n => n.Qualifications).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(n => n.UserAccountId).HasDatabaseName("IX_Nurses_UserAccountId");
    }
}
