namespace ERP.Platform.Notifications;

// One entry per real trigger point that creates a Notification today (see
// NotificationService.Create's call sites) — add a new value here alongside a
// new call site, not speculatively ahead of one.
public enum NotificationCategory
{
    // Backfill value only — the migration that added this column defaults
    // existing rows to this rather than guessing a real category for them.
    // Never assigned by Create(); not offered as a mute-able preference.
    Uncategorized,
    LeaveDecision,
    Recruitment,
    DeviceAlert,
    ReviewReady,
    GrievanceDecision,
    SalaryRevisionDecision,
    SurveyPublished,
    Announcement,
    LowStock,
    NewSalesOrder,
    QuotationAccepted,
    PurchaseOrderApproved,
    RfqReceived,
    StockTransferCompleted,
    InspectionFailed,
    CorrectiveActionOverdue,
    WorkOrderCompleted,
    AssetDueForDepreciation,
    ContractApprovalRequested,
    ShiftRotaAssigned,
    TaxDeclarationWindowOpened,
    ProofDocumentReviewDecision,
    WorkflowApprovalRequested,
    WorkflowDecision,
    StockAdjustmentApprovalRequested,
    TicketAssigned,
    NoticePeriodStarted,
    AssetTransferApprovalRequested,
    SubscriptionTicketRaised,
    ScheduledReportDelivered
}
