using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Triage;

internal sealed class TriageAssessmentRepository(HospitalManagementDbContext dbContext) : ITriageAssessmentRepository
{
    public Task<TriageAssessment?> FindAsync(Guid requestId, bool forUpdate, CancellationToken cancellationToken)
    {
        var query = dbContext.TriageAssessments.Include(assessment => assessment.DecisionHistory);
        return (forUpdate ? query : query.AsNoTracking())
            .SingleOrDefaultAsync(assessment => assessment.AppointmentRequestId == requestId, cancellationToken);
    }

    public void Add(TriageAssessment assessment) => dbContext.TriageAssessments.Add(assessment);
}
