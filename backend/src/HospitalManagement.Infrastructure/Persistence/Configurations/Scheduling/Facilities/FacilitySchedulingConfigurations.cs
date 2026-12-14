using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Scheduling.Facilities;

internal sealed class FacilityVisitTypeConfiguration : IEntityTypeConfiguration<FacilityVisitTypeRow>
{
    public void Configure(EntityTypeBuilder<FacilityVisitTypeRow> builder)
    {
        builder.ToTable("FacilityVisitTypes");
        builder.HasKey(row => new { row.FacilityId, row.VisitType });
        builder.Property(row => row.VisitType).HasStringEnumConversion();
        builder.HasOne<Facility>().WithMany().HasForeignKey(row => row.FacilityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DoctorFacilityAssignmentConfiguration : IEntityTypeConfiguration<DoctorFacilityAssignment>
{
    public void Configure(EntityTypeBuilder<DoctorFacilityAssignment> builder)
    {
        builder.ToTable("DoctorFacilityAssignments");
        builder.HasKey(row => new { row.FacilityId, row.DoctorId });
        builder.HasIndex(row => row.DoctorId);
        builder.HasOne<Facility>().WithMany().HasForeignKey(row => row.FacilityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(row => row.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NurseFacilityAssignmentConfiguration : IEntityTypeConfiguration<NurseFacilityAssignment>
{
    public void Configure(EntityTypeBuilder<NurseFacilityAssignment> builder)
    {
        builder.ToTable("NurseFacilityAssignments");
        builder.HasKey(row => new { row.FacilityId, row.NurseId });
        builder.HasIndex(row => row.NurseId);
        builder.HasOne<Facility>().WithMany().HasForeignKey(row => row.FacilityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Nurse>().WithMany().HasForeignKey(row => row.NurseId).OnDelete(DeleteBehavior.Restrict);
    }
}
