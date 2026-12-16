using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record AppointmentProposal
{
    public Guid? DoctorId { get; }
    public Guid FacilityId { get; }
    public Guid? RoomId { get; }
    public Guid? NurseId { get; }
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }
    public DateTimeOffset ExpiresAt { get; }
    public ProposalStatus Status { get; }
    public string? RejectionReason { get; }

    public AppointmentProposal(
        Guid? doctorId,
        Guid facilityId,
        Guid? roomId,
        DateTimeOffset start,
        DateTimeOffset end,
        DateTimeOffset expiresAt,
        ProposalStatus status = ProposalStatus.Pending,
        string? rejectionReason = null,
        Guid? nurseId = null)
    {
        if (doctorId == Guid.Empty)
        {
            throw new ArgumentException("Doctor id cannot be empty.", nameof(doctorId));
        }

        if (facilityId == Guid.Empty)
        {
            throw new ArgumentException("Facility id is required.", nameof(facilityId));
        }

        if (roomId == Guid.Empty)
        {
            throw new ArgumentException("Room id cannot be empty.", nameof(roomId));
        }

        if (nurseId == Guid.Empty)
        {
            throw new ArgumentException("Nurse id cannot be empty.", nameof(nurseId));
        }

        if (end <= start)
        {
            throw new ArgumentException("Proposal end must be after start.", nameof(end));
        }

        if (expiresAt == default)
        {
            throw new ArgumentException("Proposal expiry is required.", nameof(expiresAt));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Proposal status is not valid.");
        }

        if (status == ProposalStatus.Rejected && string.IsNullOrWhiteSpace(rejectionReason))
        {
            throw new ArgumentException("Rejection reason is required for a rejected proposal.", nameof(rejectionReason));
        }

        if (status != ProposalStatus.Rejected && !string.IsNullOrWhiteSpace(rejectionReason))
        {
            throw new ArgumentException(
                "Rejection reason is only valid for a rejected proposal.",
                nameof(rejectionReason));
        }

        DoctorId = doctorId;
        FacilityId = facilityId;
        RoomId = roomId;
        NurseId = nurseId;
        Start = start;
        End = end;
        ExpiresAt = expiresAt;
        Status = status;
        RejectionReason = string.IsNullOrWhiteSpace(rejectionReason) ? null : rejectionReason.Trim();
    }

    public bool IsExpired(DateTimeOffset now) => Status == ProposalStatus.Pending && now >= ExpiresAt;

    public AppointmentProposal Accept() => Accept(DateTimeOffset.UtcNow);

    public AppointmentProposal Accept(DateTimeOffset now)
    {
        if (Status != ProposalStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending proposal can be accepted.");
        }

        if (IsExpired(now))
        {
            throw new InvalidOperationException("The proposal has expired.");
        }

        return new AppointmentProposal(
            DoctorId,
            FacilityId,
            RoomId,
            Start,
            End,
            ExpiresAt,
            ProposalStatus.Accepted,
            nurseId: NurseId);
    }

    public AppointmentProposal Reject(string reason)
    {
        if (Status != ProposalStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending proposal can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Rejection reason is required.", nameof(reason));
        }

        return new AppointmentProposal(
            DoctorId,
            FacilityId,
            RoomId,
            Start,
            End,
            ExpiresAt,
            ProposalStatus.Rejected,
            reason,
            NurseId);
    }

    public AppointmentProposal Expire()
    {
        if (Status != ProposalStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending proposal can expire.");
        }

        return new AppointmentProposal(
            DoctorId,
            FacilityId,
            RoomId,
            Start,
            End,
            ExpiresAt,
            ProposalStatus.Expired,
            nurseId: NurseId);
    }
}
