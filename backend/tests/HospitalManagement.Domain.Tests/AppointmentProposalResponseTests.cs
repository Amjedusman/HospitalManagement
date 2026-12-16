using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Exceptions;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Domain.Tests;

public sealed class AppointmentProposalResponseTests
{
    [Fact]
    public void AnotherSlotRecordsFirstIntentAndMakesTheUnchangedOfferNonActionable()
    {
        var (request, offer) = Proposal();
        var first = offer.ExpiresAt.AddMinutes(1);
        request.RequestAnotherSlot(first);
        request.RequestAnotherSlot(first.AddHours(1));
        Assert.Equal(first, request.AnotherSlotRequestedAt);
        Assert.Same(offer, request.Proposal);
        Assert.Throws<AppointmentRequestDomainException>(() => request.AcceptProposal(first));
        Assert.Throws<AppointmentRequestDomainException>(() => request.RejectProposal("Reason", first));
    }

    [Fact]
    public void AcceptanceAndRejectionRequireUnexpiredPendingOffer()
    {
        var (request, offer) = Proposal();
        Assert.Throws<AppointmentRequestDomainException>(() => request.AcceptProposal(offer.ExpiresAt));
        Assert.Throws<AppointmentRequestDomainException>(() => request.RejectProposal("Reason", offer.ExpiresAt));
        request.AcceptProposal(offer.ExpiresAt.AddMinutes(-1));
        Assert.Equal(AppointmentRequestStatus.Accepted, request.Status);
        Assert.Equal(offer.NurseId, request.Proposal!.NurseId);
        Assert.Throws<AppointmentRequestDomainException>(() => request.AcceptProposal());
        Assert.Throws<AppointmentRequestDomainException>(() => request.RequestAnotherSlot(offer.Start));
    }

    private static (AppointmentRequest Request, AppointmentProposal Proposal) Proposal()
    {
        var reason = new ClinicalSelection([new(Guid.NewGuid(), "visit", "Visit")], null);
        var empty = new ClinicalSelection([], null);
        var request = new AppointmentRequest(Guid.NewGuid(),
            new(new VisitSelections(reason, reason), visitType: VisitType.Consultation),
            new(new ClinicalContextSelections(empty, empty, new AllergyReport(AllergyReportStatus.NoKnownAllergies, empty))),
            new AppointmentPreferences(preferredFacilityId: Guid.NewGuid(), preferredDoctorId: Guid.NewGuid(),
                department: "General Medicine"), TriageConsent.Granted());
        request.Submit();
        request.StartValidation();
        request.RecordValidationOutcome(true);
        request.RecordTriageDecision(TriageDecision.Routine);
        var now = DateTimeOffset.UtcNow;
        var proposal = new AppointmentProposal(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            now.AddDays(1), now.AddDays(1).AddHours(1), now.AddHours(1), nurseId: Guid.NewGuid());
        request.CreateProposal(proposal);
        return (request, proposal);
    }
}
