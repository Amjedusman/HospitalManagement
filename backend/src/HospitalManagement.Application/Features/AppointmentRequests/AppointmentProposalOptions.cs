namespace HospitalManagement.Application.Features.AppointmentRequests;

public sealed class AppointmentProposalOptions
{
    public string? LifetimeMinutes { get; init; }
    public Dictionary<string, ProposalVisitPolicy> VisitTypes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ProposalVisitPolicy
{
    // Bind scalar text so a malformed value affects its own visit type instead of preventing startup.
    public string? DurationMinutes { get; init; }
    public string? RequiresDoctor { get; init; }
    public string? RequiresNurse { get; init; }
    public string? RequiresRoom { get; init; }
    public string? DoctorSpecialty { get; init; }
    public string? NurseSpecialty { get; init; }
    public string? RoomType { get; init; }
}
