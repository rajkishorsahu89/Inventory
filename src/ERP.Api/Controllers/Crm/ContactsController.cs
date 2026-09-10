using ERP.Modules.Crm.Application.Contacts.CreateContact;
using ERP.Modules.Crm.Application.Contacts.GetContacts;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/contacts")]
[Authorize]
[RequireModule("CRM")]
public class ContactsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ContactsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [RequirePermission("Contact.View")]
    public async Task<ActionResult<IReadOnlyList<ContactDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetContactsQuery(), cancellationToken));

    [HttpPost]
    [RequirePermission("Contact.Create")]
    public async Task<ActionResult<Guid>> Create(CreateContactCommand command, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));
}
