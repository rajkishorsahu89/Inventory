namespace ERP.Api.ComplianceExports;

// One deductee's aggregated figures for a Form 24Q quarter — a simplification of
// the real return (which has one entry per deduction, i.e. potentially one per
// month), aggregated here into one row per employee per quarter. DateOfDeduction is
// the quarter's own end date, not a per-payment date, for the same reason.
public record Form24QRow(
    int SlNo,
    string EmployeePan,
    string PanStatus,
    string EmployeeName,
    string Section,
    decimal AmountPaidOrCredited,
    decimal TaxDeducted,
    DateOnly DateOfDeduction);
