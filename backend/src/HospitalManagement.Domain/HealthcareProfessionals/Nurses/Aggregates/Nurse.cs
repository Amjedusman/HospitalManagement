using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Exceptions;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.ValueObjects;

namespace HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;

public sealed class Nurse
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<NursingSpecialty> _nursingSpecialties = new();
    private readonly List<NursingQualification> _qualifications = new();

    public IReadOnlyCollection<NursingSpecialty> NursingSpecialties => _nursingSpecialties.AsReadOnly();
    public IReadOnlyCollection<NursingQualification> Qualifications => _qualifications.AsReadOnly();

    private Nurse()
    {
    }

    public Nurse(
        Guid userAccountId,
        string firstName,
        string lastName,
        IEnumerable<NursingSpecialty>? nursingSpecialties = null,
        IEnumerable<NursingQualification>? qualifications = null)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new NurseDomainException("User account id is required.");
        }

        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
        UserAccountId = userAccountId;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;

        if (nursingSpecialties is not null)
        {
            foreach (var specialty in nursingSpecialties)
            {
                AddNursingSpecialty(specialty);
            }
        }

        if (qualifications is not null)
        {
            foreach (var qualification in qualifications)
            {
                AddQualification(qualification);
            }
        }
    }

    public void UpdateName(string firstName, string lastName)
    {
        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
    }

    public void AddNursingSpecialty(NursingSpecialty specialty)
    {
        if (specialty is null)
        {
            throw new ArgumentNullException(nameof(specialty));
        }

        if (_nursingSpecialties.Any(
                s => string.Equals(s.Name, specialty.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NurseDomainException($"Nursing specialty '{specialty.Name}' is already recorded for this nurse.");
        }

        _nursingSpecialties.Add(specialty);
    }

    public void RemoveNursingSpecialty(string specialtyName)
    {
        if (string.IsNullOrWhiteSpace(specialtyName))
        {
            throw new ArgumentException("Nursing specialty name is required.", nameof(specialtyName));
        }

        var existing = _nursingSpecialties.FirstOrDefault(
            s => string.Equals(s.Name, specialtyName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (existing is null)
        {
            throw new NurseDomainException($"Nursing specialty '{specialtyName}' is not recorded for this nurse.");
        }

        _nursingSpecialties.Remove(existing);
    }

    public void AddQualification(NursingQualification qualification)
    {
        if (qualification is null)
        {
            throw new ArgumentNullException(nameof(qualification));
        }

        var duplicate = _qualifications.Any(q =>
            string.Equals(q.Title, qualification.Title, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(q.Institution, qualification.Institution, StringComparison.OrdinalIgnoreCase) &&
            q.YearObtained == qualification.YearObtained);

        if (duplicate)
        {
            throw new NurseDomainException("This qualification is already recorded for this nurse.");
        }

        _qualifications.Add(qualification);
    }

    public void RemoveQualification(NursingQualification qualification)
    {
        if (qualification is null)
        {
            throw new ArgumentNullException(nameof(qualification));
        }

        if (!_qualifications.Remove(qualification))
        {
            throw new NurseDomainException("This qualification is not recorded for this nurse.");
        }
    }

    private static string ValidateName(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Name is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Name cannot exceed 100 characters.", paramName);
        }

        return trimmed;
    }
}
