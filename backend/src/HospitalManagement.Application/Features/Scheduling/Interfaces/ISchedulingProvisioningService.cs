using HospitalManagement.Application.Features.Scheduling.DTO.Requests;

namespace HospitalManagement.Application.Features.Scheduling.Interfaces;

public interface ISchedulingProvisioningService
{
    Task ImportAsync(SchedulingProvisioningInput input, CancellationToken cancellationToken);
}
