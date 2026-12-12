using HospitalManagement.Domain.ClinicalRecords.Entities;
using HospitalManagement.Domain.ClinicalRecords.Enums;
using HospitalManagement.Domain.ClinicalRecords.Exceptions;
using HospitalManagement.Domain.ClinicalRecords.Rules;
using HospitalManagement.Domain.ClinicalRecords.ValueObjects;

namespace HospitalManagement.Domain.ClinicalRecords.Aggregates;

public sealed class ClinicalRecord
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid HealthcareProfessionalId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public ClinicalRecordType RecordType { get; private set; }
    public string Title { get; private set; } = null!;
    public ClinicalRecordStatus Status { get; private set; }
    public string? Summary { get; private set; }
    public VitalSigns? VitalSigns { get; private set; }
    public string? AmendmentReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? FinalizedAt { get; private set; }

    private readonly List<ClinicalNote> _notes = new();

    public IReadOnlyCollection<ClinicalNote> Notes => _notes.AsReadOnly();

    private ClinicalRecord()
    {
    }

    public ClinicalRecord(
        Guid patientId,
        Guid healthcareProfessionalId,
        ClinicalRecordType recordType,
        string title,
        Guid? appointmentId = null)
    {
        if (patientId == Guid.Empty)
        {
            throw new ClinicalRecordDomainException("Patient id is required.");
        }

        if (healthcareProfessionalId == Guid.Empty)
        {
            throw new ClinicalRecordDomainException("Healthcare professional id is required.");
        }

        if (appointmentId == Guid.Empty)
        {
            throw new ClinicalRecordDomainException("Appointment id cannot be empty.");
        }

        if (!Enum.IsDefined(recordType))
        {
            throw new ClinicalRecordDomainException("Clinical record type is not valid.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ClinicalRecordDomainException("Clinical record title is required.");
        }

        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length > 200)
        {
            throw new ClinicalRecordDomainException("Clinical record title cannot exceed 200 characters.");
        }

        Id = Guid.NewGuid();
        PatientId = patientId;
        HealthcareProfessionalId = healthcareProfessionalId;
        AppointmentId = appointmentId;
        RecordType = recordType;
        Title = trimmedTitle;
        Status = ClinicalRecordStatus.Draft;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void AddNote(Guid authorId, string content)
    {
        if (Status != ClinicalRecordStatus.Draft)
        {
            throw new ClinicalRecordDomainException("Notes can only be added to a draft clinical record.");
        }

        _notes.Add(new ClinicalNote(authorId, content));
        Touch();
    }

    public void RecordVitalSigns(VitalSigns vitalSigns)
    {
        if (Status != ClinicalRecordStatus.Draft)
        {
            throw new ClinicalRecordDomainException("Vital signs can only be recorded on a draft clinical record.");
        }

        VitalSigns = vitalSigns ?? throw new ArgumentNullException(nameof(vitalSigns));
        Touch();
    }

    public void SetSummary(string? summary)
    {
        if (Status != ClinicalRecordStatus.Draft)
        {
            throw new ClinicalRecordDomainException("Only a draft clinical record can be edited.");
        }

        Summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim();
        Touch();
    }

    public void FinalizeRecord()
    {
        ClinicalRecordFinalizationRule.EnsureCanFinalize(this);

        Status = ClinicalRecordStatus.Finalized;
        FinalizedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Amend(string reason)
    {
        if (Status != ClinicalRecordStatus.Finalized)
        {
            throw new ClinicalRecordDomainException("Only a finalized clinical record can be amended.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ClinicalRecordDomainException("An amendment reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 1000)
        {
            throw new ClinicalRecordDomainException("Amendment reason cannot exceed 1000 characters.");
        }

        Status = ClinicalRecordStatus.Amended;
        AmendmentReason = trimmedReason;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
