namespace HospitalManagement.Application.Features.Administrators.DTO.Requests;

public sealed record UserDirectoryQuery(string? Role, string? Search, int Page = 1);
