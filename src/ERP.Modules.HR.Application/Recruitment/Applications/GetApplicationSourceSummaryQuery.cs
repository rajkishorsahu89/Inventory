using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public record GetApplicationSourceSummaryQuery : IRequest<IReadOnlyList<ApplicationSourceSummaryDto>>;
