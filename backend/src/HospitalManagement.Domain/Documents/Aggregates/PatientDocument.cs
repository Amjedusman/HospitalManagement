using HospitalManagement.Domain.Documents.Enums;
using HospitalManagement.Domain.Documents.Exceptions;
using HospitalManagement.Domain.Documents.ValueObjects;

namespace HospitalManagement.Domain.Documents.Aggregates;

public sealed class PatientDocument
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public string FileName { get; private set; } = null!;
    public DocumentType DocumentType { get; private set; }
    public string StorageReference { get; private set; } = null!;
    public DocumentMetadata Metadata { get; private set; } = null!;
    public string? Description { get; private set; }
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private PatientDocument()
    {
    }

    public PatientDocument(
        Guid patientId,
        string fileName,
        DocumentType documentType,
        string storageReference,
        DocumentMetadata metadata,
        string? description = null)
    {
        if (patientId == Guid.Empty)
        {
            throw new DocumentDomainException("Patient id is required.");
        }

        if (!Enum.IsDefined(documentType))
        {
            throw new DocumentDomainException("Document type is not valid.");
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new DocumentDomainException("Document file name is required.");
        }

        if (string.IsNullOrWhiteSpace(storageReference))
        {
            throw new DocumentDomainException("Document storage reference is required.");
        }

        var trimmedFileName = fileName.Trim();
        var trimmedStorageReference = storageReference.Trim();
        if (trimmedFileName.Length > 255)
        {
            throw new DocumentDomainException("Document file name cannot exceed 255 characters.");
        }

        if (trimmedStorageReference.Length > 500)
        {
            throw new DocumentDomainException("Document storage reference cannot exceed 500 characters.");
        }

        Id = Guid.NewGuid();
        PatientId = patientId;
        FileName = trimmedFileName;
        DocumentType = documentType;
        StorageReference = trimmedStorageReference;
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
        Description = ValidateDescription(description);
        Status = DocumentStatus.Active;
        UploadedAt = DateTimeOffset.UtcNow;
        UpdatedAt = UploadedAt;
    }

    public void UpdateDescription(string? description)
    {
        if (Status != DocumentStatus.Active)
        {
            throw new DocumentDomainException("Only an active document can be edited.");
        }

        Description = ValidateDescription(description);
        Touch();
    }

    public void Archive()
    {
        if (Status != DocumentStatus.Active)
        {
            throw new DocumentDomainException("Only an active document can be archived.");
        }

        Status = DocumentStatus.Archived;
        Touch();
    }

    public void Restore()
    {
        if (Status != DocumentStatus.Archived)
        {
            throw new DocumentDomainException("Only an archived document can be restored.");
        }

        Status = DocumentStatus.Active;
        Touch();
    }

    public void MarkDeleted()
    {
        if (Status == DocumentStatus.Deleted)
        {
            throw new DocumentDomainException("Document is already deleted.");
        }

        Status = DocumentStatus.Deleted;
        Touch();
    }

    private static string? ValidateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();
        if (trimmed.Length > 1000)
        {
            throw new DocumentDomainException("Document description cannot exceed 1000 characters.");
        }

        return trimmed;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
