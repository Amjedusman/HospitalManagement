using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Features.AppointmentRequests.Interfaces;

public interface IAppointmentRequestService
{
    Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> CreateDraftAsync(
        Guid accountId, AppointmentRequestInput input, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> UpdateDraftAsync(
        Guid accountId, Guid requestId, AppointmentRequestInput input, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> SubmitAsync(
        Guid accountId, Guid? requestId, SubmitAppointmentRequestInput input, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<IReadOnlyList<AppointmentRequestSummary>>> ListAsync(
        Guid accountId, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentRequestDetails>> GetAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentRequestStatusResponse>> GetStatusAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentRequestPreferenceOptions>> GetOptionsAsync(
        Guid accountId, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<IReadOnlyList<AppointmentDoctorOption>>> GetDoctorOptionsAsync(
        Guid accountId, Guid? facilityId, string? department, CancellationToken cancellationToken);
    Task<AppointmentRequestResult<AppointmentCataloguePage>> SearchCatalogueAsync(
        Guid accountId, string? category, string? search, int page, CancellationToken cancellationToken);
}
