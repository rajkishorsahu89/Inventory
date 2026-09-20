using ERP.Modules.HR.Application;
using ERP.Modules.HR.Application.Assets;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Certifications;
using ERP.Modules.HR.Application.EmployeeSkills;
using ERP.Modules.HR.Application.Skills;
using ERP.Modules.HR.Application.Branches;
using ERP.Modules.HR.Application.Departments;
using ERP.Modules.HR.Application.Designations;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Employees.Documents;
using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Application.Employees.GetEmployees;
using ERP.Modules.HR.Application.Employees.JobHistory;
using ERP.Modules.HR.Application.Employees.PriorEmployment;
using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Application.Offboarding;
using ERP.Modules.HR.Application.Onboarding;
using ERP.Modules.HR.Application.Performance.Goals;
using ERP.Modules.HR.Application.Performance.Reviews;
using ERP.Modules.HR.Application.Recruitment.Applications;
using ERP.Modules.HR.Application.Recruitment.Candidates;
using ERP.Modules.HR.Application.Recruitment.Interviews;
using ERP.Modules.HR.Application.Recruitment.Offers;
using ERP.Modules.HR.Application.BiometricDevices.PullSync;
using ERP.Modules.HR.Application.Recruitment.JobPostings;
using ERP.Modules.HR.Application.Shifts;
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
using ERP.Modules.HR.Infrastructure.BiometricDevices;
using ERP.Modules.HR.Infrastructure.Documents;
using ERP.Modules.HR.Infrastructure.Persistence;
using ERP.Modules.HR.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.HR.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddHrModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<HrDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Erp")));

        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IEmployeeReadService, EmployeeReadService>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IAttendanceReadService, AttendanceReadService>();
        services.AddScoped<IBiometricDeviceRepository, BiometricDeviceRepository>();
        services.AddScoped<IBiometricPunchEventRepository, BiometricPunchEventRepository>();
        services.AddScoped<IEmployeeDeviceMappingRepository, EmployeeDeviceMappingRepository>();
        services.AddScoped<IVendorPullClient, NotConnectedVendorPullClient>();
        services.AddScoped<IPullSyncService, PullSyncService>();
        services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
        services.AddScoped<ILeaveRequestReadService, LeaveRequestReadService>();
        services.AddScoped<IHolidayRepository, HolidayRepository>();
        services.AddScoped<IHolidayReadService, HolidayReadService>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IDepartmentReadService, DepartmentReadService>();
        services.AddScoped<IDesignationRepository, DesignationRepository>();
        services.AddScoped<IDesignationReadService, DesignationReadService>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IBranchReadService, BranchReadService>();
        services.AddScoped<IShiftRepository, ShiftRepository>();
        services.AddScoped<IShiftReadService, ShiftReadService>();
        services.AddScoped<IEmployeeJobHistoryRepository, EmployeeJobHistoryRepository>();
        services.AddScoped<IEmployeeJobHistoryReadService, EmployeeJobHistoryReadService>();
        services.AddScoped<IPriorEmploymentRepository, PriorEmploymentRepository>();
        services.AddScoped<IPriorEmploymentReadService, PriorEmploymentReadService>();
        services.AddScoped<IEmployeeDocumentRepository, EmployeeDocumentRepository>();
        services.AddScoped<IEmployeeDocumentReadService, EmployeeDocumentReadService>();
        services.AddScoped<IEmployeeDocumentStorage, LocalEmployeeDocumentStorage>();
        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<IGoalReadService, GoalReadService>();
        services.AddScoped<IPerformanceReviewRepository, PerformanceReviewRepository>();
        services.AddScoped<IPerformanceReviewReadService, PerformanceReviewReadService>();
        services.AddScoped<IOnboardingTaskRepository, OnboardingTaskRepository>();
        services.AddScoped<IOnboardingTaskReadService, OnboardingTaskReadService>();
        services.AddScoped<IOffboardingTaskRepository, OffboardingTaskRepository>();
        services.AddScoped<IOffboardingTaskReadService, OffboardingTaskReadService>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IAssetReadService, AssetReadService>();
        services.AddScoped<IExitInterviewRepository, ExitInterviewRepository>();
        services.AddScoped<IExitInterviewReadService, ExitInterviewReadService>();
        services.AddScoped<IEmployeeCaseRepository, EmployeeCaseRepository>();
        services.AddScoped<IEmployeeCaseReadService, EmployeeCaseReadService>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<ISkillReadService, SkillReadService>();
        services.AddScoped<IEmployeeSkillRepository, EmployeeSkillRepository>();
        services.AddScoped<IEmployeeSkillReadService, EmployeeSkillReadService>();
        services.AddScoped<ICertificationRepository, CertificationRepository>();
        services.AddScoped<ICertificationReadService, CertificationReadService>();
        services.AddScoped<IJobPostingRepository, JobPostingRepository>();
        services.AddScoped<IJobPostingReadService, JobPostingReadService>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<ICandidateReadService, CandidateReadService>();
        services.AddScoped<IResumeStorage, LocalResumeStorage>();
        services.AddScoped<IJobApplicationRepository, JobApplicationRepository>();
        services.AddScoped<IJobApplicationReadService, JobApplicationReadService>();
        services.AddScoped<IInterviewRepository, InterviewRepository>();
        services.AddScoped<IInterviewReadService, InterviewReadService>();
        services.AddScoped<IOfferRepository, OfferRepository>();
        services.AddScoped<IOfferReadService, OfferReadService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(GetEmployeesQuery).Assembly));
        services.AddValidatorsFromAssembly(typeof(GetEmployeesQuery).Assembly);

        return services;
    }
}
