using HospitalManagement.Domain.Triage.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ITriageAssessmentRepository
{
    Task<TriageAssessment?> FindAsync(Guid requestId, bool forUpdate, CancellationToken cancellationToken);
    void Add(TriageAssessment assessment);
}
