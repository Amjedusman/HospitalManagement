using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Triage.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.AppointmentRequests;

internal sealed class AppointmentRequestConfiguration : IEntityTypeConfiguration<AppointmentRequest>
{
    public void Configure(EntityTypeBuilder<AppointmentRequest> builder)
    {
        builder.ToTable("AppointmentRequests");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        builder.Property(r => r.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(r => r.Status).IsRequired().HasStringEnumConversion();
        builder.Property(r => r.ProposalDiagnostic).HasMaxLength(64);

        builder.Property(r => r.LatestTriageDecision).HasStringEnumConversion();
        builder.Property(r => r.TriageModelVersion);
        builder.Property(r => r.AnotherSlotRequestedAt);
        builder.Property(r => r.ValidationFailureReason).HasMaxLength(500);
        builder.Property(r => r.TriageFailureReason).HasMaxLength(500);
        builder.Property(r => r.ReferralReason).HasMaxLength(500);
        builder.Property(r => r.CancellationReason).HasMaxLength(500);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();
        builder.Property(r => r.SubmittedAt);
        builder.Property(r => r.TriageStartedAt);
        builder.Property(r => r.TriagedAt);

        // Small, single-instance value objects are table-split into the owner's table.
        builder.OwnsOne(r => r.VisitDetails, visit =>
        {
            visit.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
            AppointmentSelectionJson.ConfigureVisit(
                visit.Property(v => v.Selections).HasColumnName("VisitDetails_StructuredSelections"));
            visit.Property(v => v.DurationInDays).HasColumnName("VisitDetails_DurationInDays");
            visit.Property(v => v.SymptomOnset).HasColumnName("VisitDetails_SymptomOnset").HasColumnType("date");
            visit.Property(v => v.VisitType).HasColumnName("VisitDetails_VisitType").HasStringEnumConversion();
        });

        builder.OwnsOne(r => r.ClinicalContext, context =>
        {
            context.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
            AppointmentSelectionJson.ConfigureClinicalContext(
                context.Property(c => c.Selections).HasColumnName("ClinicalContext_StructuredSelections"));
            context.Property(c => c.PregnancyStatus).HasColumnName("ClinicalContext_PregnancyStatus").HasStringEnumConversion();
        });

        builder.OwnsOne(r => r.AppointmentPreferences, preferences =>
        {
            preferences.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
            preferences.Property(p => p.EarliestDate).HasColumnName("Preferences_EarliestDate").HasColumnType("date");
            preferences.Property(p => p.LatestDate).HasColumnName("Preferences_LatestDate").HasColumnType("date");
            preferences.Property(p => p.PreferredTimeOfDay)
                .HasColumnName("Preferences_PreferredTimeOfDay")
                .HasStringEnumConversion();
            preferences.Property(p => p.PreferredDoctorId).HasColumnName("Preferences_PreferredDoctorId");
            preferences.Property(p => p.PreferredFacilityId).HasColumnName("Preferences_PreferredFacilityId");
            preferences.Property(p => p.Department).HasColumnName("Preferences_Department")
                .HasMaxLength(HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates.Doctor.DepartmentMaxLength);
        });

        builder.OwnsOne(r => r.TriageConsent, consent =>
        {
            consent.Property<uint>("Version").HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
            consent.Property(c => c.IsGranted).HasColumnName("TriageConsent_IsGranted").IsRequired();
            consent.Property(c => c.GrantedAt).HasColumnName("TriageConsent_GrantedAt");
            consent.Property(c => c.ConsentVersion).HasColumnName("TriageConsent_ConsentVersion");
        });

        // Proposal is an optional value object, not a separate root. It is stored as a
        // single nullable JSON column: its non-nullable CLR members cannot be made
        // nullable columns, and EF cannot bind its constructor as an owned navigation.
        builder.Property(r => r.Proposal)
            .HasConversion(ValueObjectConverters.NullableAppointmentProposal)
            .HasColumnName("Proposal");

        builder.HasIndex(r => r.PatientId).HasDatabaseName("IX_AppointmentRequests_PatientId");
        builder.HasIndex(r => new { r.Status, r.SubmittedAt })
            .HasDatabaseName("IX_AppointmentRequests_Status_SubmittedAt");
    }
}
