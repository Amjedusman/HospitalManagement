using HospitalManagement.Domain.RefillRequests.Enums;

namespace HospitalManagement.Domain.RefillRequests.Rules;

public static class RefillRequestTransitionRule
{
    public static bool CanStartReview(RefillRequestStatus status) => status == RefillRequestStatus.Submitted;

    public static bool CanApprove(RefillRequestStatus status) => status == RefillRequestStatus.UnderReview;

    public static bool CanReject(RefillRequestStatus status) => status == RefillRequestStatus.UnderReview;

    public static bool CanDispense(RefillRequestStatus status) => status == RefillRequestStatus.Approved;

    public static bool CanCancel(RefillRequestStatus status) =>
        status is RefillRequestStatus.Submitted or RefillRequestStatus.UnderReview;
}
