using HospitalManagement.Domain.Medications.Enums;
using HospitalManagement.Domain.Medications.Exceptions;
using HospitalManagement.Domain.Medications.Rules;
using HospitalManagement.Domain.Medications.ValueObjects;

namespace HospitalManagement.Domain.Medications.Aggregates;

public sealed class Medication
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid PrescriberId { get; private set; }
    public string Name { get; private set; } = null!;
    public Dosage Dosage { get; private set; } = null!;
    public MedicationRoute Route { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string Instructions { get; private set; } = null!;
    public MedicationStatus Status { get; private set; }
    public int RefillsRemaining { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Medication()
    {
    }

    public Medication(
        Guid patientId,
        Guid prescriberId,
        string name,
        Dosage dosage,
        MedicationRoute route,
        DateOnly startDate,
        string instructions,
        DateOnly? endDate = null,
        int refillsRemaining = 0)
    {
        if (patientId == Guid.Empty)
        {
            throw new MedicationDomainException("Patient id is required.");
        }

        if (prescriberId == Guid.Empty)
        {
            throw new MedicationDomainException("Prescriber id is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new MedicationDomainException("Medication name is required.");
        }

        if (!Enum.IsDefined(route))
        {
            throw new MedicationDomainException("Medication route is not valid.");
        }

        if (startDate == default)
        {
            throw new MedicationDomainException("Medication start date is required.");
        }

        if (endDate.HasValue && endDate.Value <= startDate)
        {
            throw new MedicationDomainException("Medication end date must be after start date.");
        }

        if (string.IsNullOrWhiteSpace(instructions))
        {
            throw new MedicationDomainException("Medication instructions are required.");
        }

        if (refillsRemaining < 0)
        {
            throw new MedicationDomainException("Refills remaining cannot be negative.");
        }

        var trimmedName = name.Trim();
        var trimmedInstructions = instructions.Trim();
        if (trimmedName.Length > 200)
        {
            throw new MedicationDomainException("Medication name cannot exceed 200 characters.");
        }

        if (trimmedInstructions.Length > 2000)
        {
            throw new MedicationDomainException("Medication instructions cannot exceed 2000 characters.");
        }

        Id = Guid.NewGuid();
        PatientId = patientId;
        PrescriberId = prescriberId;
        Name = trimmedName;
        Dosage = dosage ?? throw new ArgumentNullException(nameof(dosage));
        Route = route;
        StartDate = startDate;
        EndDate = endDate;
        Instructions = trimmedInstructions;
        RefillsRemaining = refillsRemaining;
        Status = MedicationStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateInstructions(string instructions)
    {
        if (Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can have its instructions changed.");
        }

        if (string.IsNullOrWhiteSpace(instructions))
        {
            throw new MedicationDomainException("Medication instructions are required.");
        }

        var trimmed = instructions.Trim();
        if (trimmed.Length > 2000)
        {
            throw new MedicationDomainException("Medication instructions cannot exceed 2000 characters.");
        }

        Instructions = trimmed;
        Touch();
    }

    public void UpdateDosage(Dosage dosage)
    {
        if (Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can have its dosage changed.");
        }

        Dosage = dosage ?? throw new ArgumentNullException(nameof(dosage));
        Touch();
    }

    public void Discontinue()
    {
        if (Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can be discontinued.");
        }

        Status = MedicationStatus.Discontinued;
        Touch();
    }

    public void Complete()
    {
        if (Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can be completed.");
        }

        Status = MedicationStatus.Completed;
        Touch();
    }

    public void UseRefill()
    {
        if (Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can use a refill.");
        }

        if (RefillsRemaining <= 0)
        {
            throw new MedicationDomainException("No refills remain for this medication.");
        }

        RefillsRemaining--;
        Touch();
    }

    public void EnsureCanRequestRefill(DateOnly today) =>
        MedicationRefillEligibilityRule.EnsureCanRequestRefill(this, today);

    public bool IsActiveOn(DateOnly date) =>
        Status == MedicationStatus.Active &&
        StartDate <= date &&
        (!EndDate.HasValue || EndDate.Value >= date);

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
