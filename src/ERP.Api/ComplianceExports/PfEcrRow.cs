namespace ERP.Api.ComplianceExports;

public record PfEcrRow(
    string Uan,
    string MemberName,
    decimal GrossWages,
    decimal EpfWages,
    decimal EpsWages,
    decimal EdliWages,
    decimal EpfContriRemitted,
    decimal EpsContriRemitted,
    decimal EpfEpsDiffRemitted);
