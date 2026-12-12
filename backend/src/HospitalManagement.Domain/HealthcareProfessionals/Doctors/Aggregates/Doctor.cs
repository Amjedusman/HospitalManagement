using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Exceptions;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.ValueObjects;

namespace HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;

public sealed class Doctor
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<Specialty> _specialties = new();
    private readonly List<Qualification> _qualifications = new();

    public IReadOnlyCollection<Specialty> Specialties => _specialties.AsReadOnly();
    public IReadOnlyCollection<Qualification> Qualifications => _qualifications.AsReadOnly();

    private Doctor()
    {
    }

    public Doctor(
        Guid userAccountId,
        string firstName,
        string lastName,
        IEnumerable<Specialty>? specialties = null,
        IEnumerable<Qualification>? qualifications = null)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new DoctorDomainException("User account id is required.");
        }

        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));
        UserAccountId = userAccountId;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;

        if (specialties is not null)
        {
            foreach (var specialty in specialties)
            {
                AddSpecialty(specialty);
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

    public void AddSpecialty(Specialty specialty)
    {
        if (specialty is null)
        {
            throw new ArgumentNullException(nameof(specialty));
        }

        if (_specialties.Any(s => string.Equals(s.Name, specialty.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DoctorDomainException($"Specialty '{specialty.Name}' is already recorded for this doctor.");
        }

        _specialties.Add(specialty);
    }

    public void RemoveSpecialty(string specialtyName)
    {
        if (string.IsNullOrWhiteSpace(specialtyName))
        {
            throw new ArgumentException("Specialty name is required.", nameof(specialtyName));
        }

        var existing = _specialties.FirstOrDefault(
            s => string.Equals(s.Name, specialtyName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (existing is null)
        {
            throw new DoctorDomainException($"Specialty '{specialtyName}' is not recorded for this doctor.");
        }

        _specialties.Remove(existing);
    }

    public void AddQualification(Qualification qualification)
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
            throw new DoctorDomainException("This qualification is already recorded for this doctor.");
        }

        _qualifications.Add(qualification);
    }

    public void RemoveQualification(Qualification qualification)
    {
        if (qualification is null)
        {
            throw new ArgumentNullException(nameof(qualification));
        }

        if (!_qualifications.Remove(qualification))
        {
            throw new DoctorDomainException("This qualification is not recorded for this doctor.");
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
