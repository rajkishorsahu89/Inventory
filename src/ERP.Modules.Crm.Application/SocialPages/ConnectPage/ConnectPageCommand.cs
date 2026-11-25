using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.ConnectPage;

public record ConnectPageCommand(
    string SocialNetwork,  // "Facebook" | "Instagram"
    string PageId,
    string PageName,
    string PageAccessToken
) : IRequest<SocialPageDto>;
