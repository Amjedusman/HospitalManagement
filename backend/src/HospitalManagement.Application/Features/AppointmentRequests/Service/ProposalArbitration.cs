using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal enum ProposalPriorityResult { Clear, HigherPriority, LockSetChanged }

internal sealed class ProposalArbitration(
    IAppointmentRequestRepository requests,
    ITriageAssessmentRepository assessments,
    ISchedulingRepository repository,
    ISchedulingService scheduling,
    AppointmentProposalOptions options,
    TimeProvider clock)
{
    public async Task<ProposalPriorityResult> LockAndCheckAsync(SchedulingCandidate candidate, UrgencyBand band,
        CancellationToken ct)
    {
        var contenders = await ReadContendersAsync(candidate, band, clock.GetUtcNow(), ct);
        var locked = contenders.Select(item => item.Resources).Append(candidate.Resources).Distinct().ToArray();
        await repository.AcquireProposalLocksAsync(candidate.Resources.FacilityId, locked, ct);

        var evaluatedAt = clock.GetUtcNow();
        var current = await ReadContendersAsync(candidate, band, evaluatedAt, ct);
        if (current.Any(item => !locked.Contains(item.Resources)))
            return ProposalPriorityResult.LockSetChanged;
        return await HasValidContenderAsync(current, evaluatedAt, ct)
            ? ProposalPriorityResult.HigherPriority : ProposalPriorityResult.Clear;
    }

    public async Task<bool> IsOutrankedAsync(SchedulingCandidate candidate, UrgencyBand band,
        DateTimeOffset now, CancellationToken ct) =>
        await HasValidContenderAsync(await ReadContendersAsync(candidate, band, now, ct), now, ct);

    public Task LockOfferAsync(AppointmentRequest request, CancellationToken ct)
    {
        var offer = request.Proposal!;
        var resource = new SchedulingResources(request.PatientId, offer.FacilityId, offer.DoctorId, offer.NurseId, offer.RoomId);
        return repository.AcquireProposalLocksAsync(offer.FacilityId, [resource], ct);
    }

    private async Task<List<SchedulingCandidate>> ReadContendersAsync(SchedulingCandidate target,
        UrgencyBand band, DateTimeOffset now, CancellationToken ct)
    {
        var contenders = new List<SchedulingCandidate>();
        if (band == UrgencyBand.Urgent) return contenders;

        foreach (var request in await requests.ListPendingProposalsAsync(target.Resources.FacilityId, ct))
        {
            if (request.Status != AppointmentRequestStatus.ProposalSent || request.AnotherSlotRequestedAt.HasValue ||
                request.Proposal is not { Status: ProposalStatus.Pending } offer || offer.IsExpired(now) ||
                offer.FacilityId != target.Resources.FacilityId || offer.Start >= target.ProtectedSchedule.End ||
                (!(offer.DoctorId.HasValue && offer.DoctorId == target.Resources.DoctorId) &&
                 !(offer.NurseId.HasValue && offer.NurseId == target.Resources.NurseId) &&
                 !(offer.RoomId.HasValue && offer.RoomId == target.Resources.RoomId)))
                continue;

            var assessment = await assessments.FindAsync(request.Id, false, ct);
            if (AppointmentProposalPolicy.SavedSchedulingBand(PatientTriageStatus.LatestEntry(assessment),
                    request.LatestTriageDecision) is not { } contenderBand ||
                contenderBand == UrgencyBand.Emergency || (int)contenderBand <= (int)band ||
                request.VisitDetails.VisitType is not { } visitType ||
                !AppointmentProposalPolicy.TryReadRequirements(options, visitType, out var requirements,
                    out var duration, contenderBand) || offer.End - offer.Start != duration)
                continue;

            var candidate = new SchedulingCandidate(
                new(request.PatientId, offer.FacilityId, offer.DoctorId, offer.NurseId, offer.RoomId),
                new AppointmentSchedule(offer.Start, offer.End),
                AppointmentProposalPolicy.ApplyPreferences(requirements, request.AppointmentPreferences));
            if (target.ProtectedSchedule.Start < candidate.ProtectedSchedule.End)
                contenders.Add(candidate);
        }

        return contenders;
    }

    private async Task<bool> HasValidContenderAsync(IEnumerable<SchedulingCandidate> contenders,
        DateTimeOffset now, CancellationToken ct)
    {
        foreach (var contender in contenders)
        {
            if ((await scheduling.ValidateAsync(contender, now, ct)).IsSchedulable) return true;
        }

        return false;
    }
}
