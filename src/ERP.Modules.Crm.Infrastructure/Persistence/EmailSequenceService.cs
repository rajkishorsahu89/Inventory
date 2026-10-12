using ERP.Modules.Crm.Application.EmailSequences;
using ERP.Modules.Crm.Domain.EmailSequences;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class EmailSequenceService : IEmailSequenceService
{
    private readonly CrmDbContext _db;

    public EmailSequenceService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<EmailSequenceDto>> GetAll(CancellationToken ct)
    {
        var sequences = await _db.EmailSequences
            .AsNoTracking()
            .Include(s => s.Steps)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
        return sequences.Select(ToDto).ToList();
    }

    public async Task<EmailSequenceDto?> GetById(Guid id, CancellationToken ct)
    {
        var seq = await _db.EmailSequences
            .AsNoTracking()
            .Include(s => s.Steps)
            .SingleOrDefaultAsync(s => s.Id == id, ct);
        return seq is null ? null : ToDto(seq);
    }

    public async Task<Guid> Create(Guid tenantId, CreateSequenceRequest request, CancellationToken ct)
    {
        var seq = EmailSequence.Create(tenantId, request.Name, request.Description);
        foreach (var step in request.Steps.OrderBy(s => s.DayOffset))
            seq.AddStep(step.DayOffset, step.Subject, step.Body);
        _db.EmailSequences.Add(seq);
        await _db.SaveChangesAsync(ct);
        return seq.Id;
    }

    public async Task Update(Guid id, UpdateSequenceRequest request, CancellationToken ct)
    {
        var seq = await _db.EmailSequences.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Sequence not found.");
        seq.Update(request.Name, request.Description, request.IsActive);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AddStep(Guid sequenceId, int dayOffset, string subject, string body, CancellationToken ct)
    {
        var seq = await _db.EmailSequences
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.Id == sequenceId, ct)
            ?? throw new InvalidOperationException("Sequence not found.");
        var step = seq.AddStep(dayOffset, subject, body);
        _db.EmailSequenceSteps.Add(step);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateStep(Guid sequenceId, Guid stepId, string subject, string body, CancellationToken ct)
    {
        var step = await _db.EmailSequenceSteps
            .SingleOrDefaultAsync(s => s.Id == stepId && s.SequenceId == sequenceId, ct)
            ?? throw new InvalidOperationException("Step not found.");
        step.Update(step.DayOffset, subject, body);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RemoveStep(Guid sequenceId, Guid stepId, CancellationToken ct)
    {
        var seq = await _db.EmailSequences.Include(s => s.Steps).SingleOrDefaultAsync(s => s.Id == sequenceId, ct);
        seq?.RemoveStep(stepId);
        if (seq is not null) await _db.SaveChangesAsync(ct);
    }

    public async Task ReorderSteps(Guid sequenceId, IReadOnlyList<Guid> stepIds, CancellationToken ct)
    {
        var seq = await _db.EmailSequences.Include(s => s.Steps).SingleOrDefaultAsync(s => s.Id == sequenceId, ct)
            ?? throw new InvalidOperationException("Sequence not found.");
        for (var i = 0; i < stepIds.Count; i++)
        {
            var step = seq.Steps.FirstOrDefault(s => s.Id == stepIds[i]);
            if (step is not null) step.Update(i * 3, step.Subject, step.Body);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var seq = await _db.EmailSequences.FindAsync([id], ct);
        if (seq is null) return;
        _db.EmailSequences.Remove(seq);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SequenceEnrollmentDto>> GetEnrollments(Guid sequenceId, CancellationToken ct)
    {
        var rows = await _db.SequenceEnrollments
            .AsNoTracking()
            .Where(e => e.SequenceId == sequenceId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(ct);
        return rows.Select(ToEnrollmentDto).ToList();
    }

    public async Task<IReadOnlyList<SequenceEnrollmentDto>> GetEnrollmentsForContact(string contactType, Guid contactId, CancellationToken ct)
    {
        var rows = await _db.SequenceEnrollments
            .AsNoTracking()
            .Where(e => e.ContactType == contactType && e.ContactId == contactId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(ct);
        return rows.Select(ToEnrollmentDto).ToList();
    }

    public async Task<Guid> Enroll(Guid tenantId, Guid sequenceId, string contactType, Guid contactId, CancellationToken ct)
    {
        var existing = await _db.SequenceEnrollments
            .AsNoTracking()
            .AnyAsync(e => e.SequenceId == sequenceId && e.ContactType == contactType && e.ContactId == contactId && e.Status == "Active", ct);
        if (existing)
            throw new InvalidOperationException("Contact is already actively enrolled in this sequence.");

        var enrollment = SequenceEnrollment.Create(tenantId, sequenceId, contactType, contactId);
        _db.SequenceEnrollments.Add(enrollment);
        await _db.SaveChangesAsync(ct);
        return enrollment.Id;
    }

    public async Task UpdateEnrollmentStatus(Guid enrollmentId, string status, CancellationToken ct)
    {
        var enrollment = await _db.SequenceEnrollments.FindAsync([enrollmentId], ct)
            ?? throw new InvalidOperationException("Enrollment not found.");
        enrollment.UpdateStatus(status);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Unenroll(Guid enrollmentId, CancellationToken ct)
    {
        var enrollment = await _db.SequenceEnrollments.FindAsync([enrollmentId], ct);
        if (enrollment is null) return;
        _db.SequenceEnrollments.Remove(enrollment);
        await _db.SaveChangesAsync(ct);
    }

    private static EmailSequenceDto ToDto(EmailSequence s) => new(
        s.Id, s.Name, s.Description, s.IsActive, s.CreatedAt, s.UpdatedAt,
        s.Steps.OrderBy(st => st.DayOffset).Select(st => new EmailSequenceStepDto(st.Id, st.DayOffset, st.Subject, st.Body)).ToList());

    private static SequenceEnrollmentDto ToEnrollmentDto(SequenceEnrollment e) => new(
        e.Id, e.SequenceId, e.ContactType, e.ContactId, e.Status, e.CurrentStepIndex, e.EnrolledAt, e.CompletedAt);
}
