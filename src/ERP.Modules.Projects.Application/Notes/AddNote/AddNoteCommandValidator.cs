using FluentValidation;

namespace ERP.Modules.Projects.Application.Notes.AddNote;

public class AddNoteCommandValidator : AbstractValidator<AddNoteCommand>
{
    public AddNoteCommandValidator()
    {
        RuleFor(x => x.Text).NotEmpty().MaximumLength(5000);
    }
}
