using HospitalManagement.Domain.ClinicalRecords.Exceptions;

namespace HospitalManagement.Domain.ClinicalRecords.Entities;

public sealed class ClinicalNote
{
    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Content { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private ClinicalNote()
    {
    }

    internal ClinicalNote(Guid authorId, string content)
    {
        if (authorId == Guid.Empty)
        {
            throw new ClinicalRecordDomainException("Note author id is required.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ClinicalRecordDomainException("Note content is required.");
        }

        var trimmed = content.Trim();
        if (trimmed.Length > 10000)
        {
            throw new ClinicalRecordDomainException("Note content cannot exceed 10000 characters.");
        }

        Id = Guid.NewGuid();
        AuthorId = authorId;
        Content = trimmed;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
