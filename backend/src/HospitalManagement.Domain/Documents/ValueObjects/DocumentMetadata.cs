namespace HospitalManagement.Domain.Documents.ValueObjects;

public sealed record DocumentMetadata
{
    public string ContentType { get; }
    public long FileSizeBytes { get; }
    public string? Checksum { get; }

    public DocumentMetadata(string contentType, long fileSizeBytes, string? checksum = null)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("Document content type is required.", nameof(contentType));
        }

        if (fileSizeBytes <= 0)
        {
            throw new ArgumentException("Document file size must be greater than zero.", nameof(fileSizeBytes));
        }

        var trimmedContentType = contentType.Trim();
        if (trimmedContentType.Length > 100)
        {
            throw new ArgumentException("Document content type cannot exceed 100 characters.", nameof(contentType));
        }

        var trimmedChecksum = string.IsNullOrWhiteSpace(checksum) ? null : checksum.Trim();
        if (trimmedChecksum is { Length: > 128 })
        {
            throw new ArgumentException("Document checksum cannot exceed 128 characters.", nameof(checksum));
        }

        ContentType = trimmedContentType;
        FileSizeBytes = fileSizeBytes;
        Checksum = trimmedChecksum;
    }
}
