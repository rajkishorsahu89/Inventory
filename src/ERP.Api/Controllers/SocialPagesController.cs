using ERP.Modules.Crm.Application.SocialPages;
using ERP.Modules.Crm.Application.SocialPages.ConnectPage;
using ERP.Modules.Crm.Application.SocialPages.CreatePost;
using ERP.Modules.Crm.Application.SocialPages.DeletePost;
using ERP.Modules.Crm.Application.SocialPages.DisconnectPage;
using ERP.Modules.Crm.Application.SocialPages.GetPagePosts;
using ERP.Modules.Crm.Application.SocialPages.GetSocialPages;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/marketing/social-pages")]
[Authorize]
[RequireModule("CRM")]
public class SocialPagesController : ControllerBase
{
    private readonly IMediator _mediator;

    public SocialPagesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<SocialPageDto>>> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetSocialPagesQuery(), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<SocialPageDto>> Connect([FromBody] ConnectPageRequest req, CancellationToken ct)
    {
        var dto = await _mediator.Send(new ConnectPageCommand(req.SocialNetwork, req.PageId, req.PageName, req.PageAccessToken), ct);
        return Ok(dto);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Disconnect(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DisconnectPageCommand(id), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/posts")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<SocialPostDto>>> GetPosts(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetPagePostsQuery(id), ct));

    [HttpPost("{id:guid}/posts")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<string>> CreatePost(Guid id, [FromBody] CreatePostRequest req, CancellationToken ct)
    {
        var postId = await _mediator.Send(new CreatePostCommand(id, req.Message, req.ImageUrl, req.ScheduledAt), ct);
        return Ok(postId);
    }

    [HttpDelete("{id:guid}/posts/{postId}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> DeletePost(Guid id, string postId, CancellationToken ct)
    {
        await _mediator.Send(new DeletePostCommand(id, postId), ct);
        return NoContent();
    }
}

public record ConnectPageRequest(string SocialNetwork, string PageId, string PageName, string PageAccessToken);
public record CreatePostRequest(string Message, string? ImageUrl, DateTime? ScheduledAt);
