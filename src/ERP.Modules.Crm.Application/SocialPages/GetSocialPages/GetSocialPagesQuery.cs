using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.GetSocialPages;

public record GetSocialPagesQuery : IRequest<IReadOnlyList<SocialPageDto>>;
