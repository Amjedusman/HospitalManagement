namespace HospitalManagement.Application.Features.Scheduling.DTO.Responses;

public sealed record FacilityOption(Guid Id, string Name, string? City = null, string? Country = null);
