using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.Triage.Entities;
using HospitalManagement.Domain.Triage.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Triage;

internal sealed class TriageAssessmentConfiguration : IEntityTypeConfiguration<TriageAssessment>
{
    private static readonly JsonSerializerOptions AuditJson = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<TriageAssessment> builder)
    {
        builder.ToTable("TriageAssessments");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        // Separate aggregate root; the request reference remains a scalar ID.
        builder.Property(a => a.AppointmentRequestId).IsRequired().HasColumnName("AppointmentRequestId");
        builder.Property(a => a.PredictedDecision).HasStringEnumConversion();
        builder.Property(a => a.AssessedAt);
        builder.Property(a => a.ModelVersion);

        builder.OwnsMany(a => a.DecisionHistory, history =>
        {
            history.ToTable("TriageDecisionHistory");
            history.HasKey(h => h.Id);
            history.Property(h => h.Id).ValueGeneratedNever();
            history.WithOwner().HasForeignKey("TriageAssessmentId");
            history.Property(h => h.Decision).HasStringEnumConversion();
            history.Property(h => h.RecordedAt).IsRequired();
            history.Property(h => h.ModelVersion);
            history.Property(h => h.Sequence).IsRequired();
            history.Property(h => h.Attempt).HasColumnType("jsonb").HasConversion(
                attempt => JsonSerializer.Serialize(attempt, AuditJson),
                json => JsonSerializer.Deserialize<TriageAttempt>(json, AuditJson));
            history.HasIndex("TriageAssessmentId", nameof(TriageDecisionHistory.Sequence))
                .IsUnique();
        });

        builder.Navigation(a => a.DecisionHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(a => a.AppointmentRequestId)
            .IsUnique()
            .HasDatabaseName("IX_TriageAssessments_AppointmentRequestId");
    }
}
