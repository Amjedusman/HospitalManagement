using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Patients.DTO.Responses;
using HospitalManagement.Application.Features.Patients.Interfaces;

namespace HospitalManagement.Application.Features.Patients.Services;

internal sealed class PatientDirectoryService(IPatientDirectoryRepository repository) : IPatientDirectoryService
{
    public Task<PatientDirectoryPage> ListAsync(string? search, int page, CancellationToken cancellationToken)
    {
        var term = search?.Trim() ?? string.Empty;
        if (term.Length > 100) throw new ValidationException("Search must be 100 characters or fewer.");
        if (page < 1 || page > int.MaxValue / 25) throw new ValidationException("Select a valid page number.");
        return repository.ListAsync(term, page, cancellationToken);
    }
}
