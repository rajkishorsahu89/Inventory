namespace ERP.Modules.HR.Domain.ShiftSwap;

public enum ShiftSwapStatus
{
    Pending,       // submitted by requesting employee, waiting for target peer
    PeerApproved,  // peer consented, waiting for manager
    Approved,      // manager approved — swap is confirmed
    Rejected,      // manager or peer rejected
    Cancelled      // requester cancelled before approval
}
