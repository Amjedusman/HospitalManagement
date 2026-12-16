using HospitalManagement.Domain.Appointments.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Appointments;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        // Cross-aggregate references remain scalar IDs; no navigations or FKs are invented.
        builder.Property(a => a.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(a => a.DoctorId).HasColumnName("DoctorId");
        builder.Property(a => a.VisitType).HasStringEnumConversion();
        builder.Property(a => a.FacilityId).IsRequired().HasColumnName("FacilityId");
        builder.Property(a => a.RoomId).HasColumnName("RoomId");
        builder.Property(a => a.NurseId).HasColumnName("NurseId");
        builder.Property(a => a.AppointmentRequestId).HasColumnName("AppointmentRequestId");

        builder.OwnsOne(a => a.Schedule, schedule =>
        {
            schedule.Property(s => s.Start).HasColumnName("Schedule_Start").IsRequired();
            schedule.Property(s => s.End).HasColumnName("Schedule_End").IsRequired();
            // Duration is derived from the interval and is intentionally not persisted.
            schedule.Ignore(s => s.Duration);
            schedule.HasIndex(s => s.Start).HasDatabaseName("IX_Appointments_Schedule_Start");
        });

        builder.Property(a => a.Status).IsRequired().HasStringEnumConversion();
        builder.Property(a => a.ReasonForVisit).IsRequired().HasMaxLength(500);
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.UpdatedAt).IsRequired();
        builder.Property(a => a.ConfirmedAt);
        builder.Property(a => a.CancelledAt);
        builder.Property(a => a.CancellationReason).HasMaxLength(500);
        builder.Property(a => a.CompletedAt);
        builder.Property(a => a.NoShowAt);

        builder.HasIndex(a => a.PatientId).HasDatabaseName("IX_Appointments_PatientId");
        builder.HasIndex(a => new { a.DoctorId, a.Status })
            .HasDatabaseName("IX_Appointments_DoctorId_Status");
        builder.HasIndex(a => new { a.NurseId, a.Status });
        builder.HasIndex(a => new { a.RoomId, a.Status });
        builder.HasIndex(a => a.AppointmentRequestId)
            .IsUnique()
            .HasFilter("\"AppointmentRequestId\" IS NOT NULL")
            .HasDatabaseName("IX_Appointments_AppointmentRequestId");
    }
}
