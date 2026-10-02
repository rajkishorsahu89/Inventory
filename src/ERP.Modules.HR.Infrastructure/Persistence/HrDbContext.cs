using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Assets;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.BiometricDevices;
using ERP.Modules.HR.Domain.Branches;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Employees.Documents;
using ERP.Modules.HR.Domain.EmployeeCases;
using ERP.Modules.HR.Domain.Holidays;
using ERP.Modules.HR.Domain.JobHistory;
using ERP.Modules.HR.Domain.Leave;
using ERP.Modules.HR.Domain.Offboarding;
using ERP.Modules.HR.Domain.Onboarding;
using ERP.Modules.HR.Domain.Performance;
using ERP.Modules.HR.Domain.PriorEmployments;
using ERP.Modules.HR.Domain.Certifications;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Modules.HR.Domain.Shifts;
using ERP.Modules.HR.Domain.Skills;
using ERP.Modules.HR.Domain.Surveys;
using ERP.Modules.HR.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class HrDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public HrDbContext(DbContextOptions<HrDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<BiometricDevice> BiometricDevices => Set<BiometricDevice>();
    public DbSet<BiometricPunchEvent> BiometricPunchEvents => Set<BiometricPunchEvent>();
    public DbSet<EmployeeDeviceMapping> EmployeeDeviceMappings => Set<EmployeeDeviceMapping>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeavePolicy> LeavePolicies => Set<LeavePolicy>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Designation> Designations => Set<Designation>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<EmployeeJobHistory> EmployeeJobHistoryEntries => Set<EmployeeJobHistory>();
    public DbSet<PriorEmployment> PriorEmploymentEntries => Set<PriorEmployment>();
    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<PerformanceReview> PerformanceReviews => Set<PerformanceReview>();
    public DbSet<OnboardingTask> OnboardingTasks => Set<OnboardingTask>();
    public DbSet<OffboardingTask> OffboardingTasks => Set<OffboardingTask>();
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<Interview> Interviews => Set<Interview>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<CandidateLoginToken> CandidateLoginTokens => Set<CandidateLoginToken>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<ExitInterview> ExitInterviews => Set<ExitInterview>();
    public DbSet<EmployeeCase> EmployeeCases => Set<EmployeeCase>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<EmployeeSkill> EmployeeSkills => Set<EmployeeSkill>();
    public DbSet<Certification> Certifications => Set<Certification>();
    public DbSet<Survey> Surveys => Set<Survey>();
    public DbSet<SurveyQuestion> SurveyQuestions => Set<SurveyQuestion>();
    public DbSet<SurveyResponse> SurveyResponses => Set<SurveyResponse>();
    public DbSet<SurveyParticipant> SurveyParticipants => Set<SurveyParticipant>();
    public DbSet<Training> Trainings => Set<Training>();
    public DbSet<TrainingEnrollment> TrainingEnrollments => Set<TrainingEnrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Default schema is "hr" (§4); Attendance opts into its own "attendance"
        // schema via its own configuration even though it lives in this same
        // DbContext/module project (§6.2 — Attendance is a subdomain of HR, not a
        // separate bounded context).
        modelBuilder.HasDefaultSchema("hr");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HrDbContext).Assembly);

        // Shared-schema multi-tenancy (§4 of the architecture plan): every query is
        // implicitly scoped to the current tenant so a handler can never leak
        // cross-tenant data by forgetting a filter.
        modelBuilder.Entity<Employee>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<AttendanceRecord>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        // BiometricDevice's normal filter is correct for every caller except
        // IBiometricDeviceRepository.GetByTokenHash, which explicitly bypasses it
        // via .IgnoreQueryFilters() — see that method's own comment.
        modelBuilder.Entity<BiometricDevice>().HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<BiometricPunchEvent>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeDeviceMapping>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<LeaveRequest>().HasQueryFilter(l => l.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<LeavePolicy>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Holiday>().HasQueryFilter(h => h.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Department>().HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Designation>().HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Branch>().HasQueryFilter(b => b.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Shift>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeJobHistory>().HasQueryFilter(h => h.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<PriorEmployment>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeDocument>().HasQueryFilter(d => d.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Goal>().HasQueryFilter(g => g.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<PerformanceReview>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<OnboardingTask>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<OffboardingTask>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Asset>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<ExitInterview>().HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeCase>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Skill>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<EmployeeSkill>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Certification>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Survey>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Training>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<TrainingEnrollment>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SurveyQuestion>().HasQueryFilter(q => q.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SurveyResponse>().HasQueryFilter(r => r.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<SurveyParticipant>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<JobPosting>().HasQueryFilter(j => j.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Candidate>().HasQueryFilter(c => c.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<JobApplication>().HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<CandidateLoginToken>().HasQueryFilter(t => t.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Interview>().HasQueryFilter(i => i.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Offer>().HasQueryFilter(o => o.TenantId == _tenantContext.TenantId);
    }
}
