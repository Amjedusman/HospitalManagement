using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Scheduling.Facilities;

internal sealed class FacilityWeeklyHoursConfiguration : IEntityTypeConfiguration<FacilityWeeklyHoursRow>
{
    public void Configure(EntityTypeBuilder<FacilityWeeklyHoursRow> builder)
    {
        builder.ToTable("FacilityWeeklyHours", table =>
        {
            table.HasCheckConstraint("CK_FacilityWeeklyHours_Day", "\"Day\" BETWEEN 0 AND 6");
            table.HasCheckConstraint("CK_FacilityWeeklyHours_Interval",
                "\"StartMinute\" >= 0 AND \"EndMinute\" <= 1440 AND \"StartMinute\" < \"EndMinute\"");
        });
        builder.HasKey(row => new { row.FacilityId, row.Day, row.StartMinute });
        builder.HasOne<Facility>().WithMany().HasForeignKey(row => row.FacilityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FacilityOverrideConfiguration : IEntityTypeConfiguration<FacilityOverrideRow>
{
    public void Configure(EntityTypeBuilder<FacilityOverrideRow> builder)
    {
        builder.ToTable("FacilityHoursOverrides");
        builder.HasKey(row => new { row.FacilityId, row.Date });
        builder.HasOne<Facility>().WithMany().HasForeignKey(row => row.FacilityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FacilityOverrideHoursConfiguration : IEntityTypeConfiguration<FacilityOverrideHoursRow>
{
    public void Configure(EntityTypeBuilder<FacilityOverrideHoursRow> builder)
    {
        builder.ToTable("FacilityOverrideHours", table => table.HasCheckConstraint("CK_FacilityOverrideHours_Interval",
            "\"StartMinute\" >= 0 AND \"EndMinute\" <= 1440 AND \"StartMinute\" < \"EndMinute\""));
        builder.HasKey(row => new { row.FacilityId, row.Date, row.StartMinute });
        builder.HasOne<FacilityOverrideRow>().WithMany().HasForeignKey(row => new { row.FacilityId, row.Date })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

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
