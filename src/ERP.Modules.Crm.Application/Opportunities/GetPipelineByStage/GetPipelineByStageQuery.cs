using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetPipelineByStage;

// Open stages only (Qualification/Proposal/Negotiation) — the point of a
// forecast is "what's still in play," not a running tally that includes deals
// already Won or Lost.
public record GetPipelineByStageQuery : IRequest<IReadOnlyList<PipelineStageSummaryDto>>;
