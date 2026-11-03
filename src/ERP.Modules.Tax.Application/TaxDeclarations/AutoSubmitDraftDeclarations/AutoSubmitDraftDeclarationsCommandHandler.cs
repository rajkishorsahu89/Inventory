using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarations.AutoSubmitDraftDeclarations;

public class AutoSubmitDraftDeclarationsCommandHandler : IRequestHandler<AutoSubmitDraftDeclarationsCommand, int>
{
    private readonly IEmployeeTaxDeclarationRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public AutoSubmitDraftDeclarationsCommandHandler(IEmployeeTaxDeclarationRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(AutoSubmitDraftDeclarationsCommand request, CancellationToken cancellationToken)
    {
        var drafts = await _repository.GetAllDraftsForFinancialYear(request.FinancialYearStartYear, cancellationToken);

        int submitted = 0;
        foreach (var draft in drafts)
        {
            try
            {
                draft.SubmitFromDraft();
                submitted++;
            }
            catch
            {
                // Skip declarations that fail validation — don't block the rest.
            }
        }

        if (submitted > 0)
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        return submitted;
    }
}
