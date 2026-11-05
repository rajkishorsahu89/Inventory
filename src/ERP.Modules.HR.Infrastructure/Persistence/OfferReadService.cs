using ERP.Modules.HR.Application.Recruitment.Offers;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class OfferReadService : IOfferReadService
{
    private readonly HrDbContext _db;

    public OfferReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<OfferDto?> GetForApplication(Guid jobApplicationId, CancellationToken cancellationToken)
        => await _db.Offers
            .AsNoTracking()
            .Where(o => o.JobApplicationId == jobApplicationId)
            .Select(o => new OfferDto(
                o.Id, o.JobApplicationId, o.OfferedCtc, o.ProposedStartDate, o.Notes,
                o.Status.ToString(), o.ExtendedAt, o.RespondedAt, o.DeclineReason, o.OfferLetterFileName,
                o.BasicMonthly, o.HraMonthly, o.SpecialAllowanceMonthly,
                o.LtaMonthly, o.MobileMonthly, o.PetrolMonthly, o.DriverMonthly,
                o.ProfessionalImprovementMonthly, o.InternetMonthly))
            .SingleOrDefaultAsync(cancellationToken);
}
