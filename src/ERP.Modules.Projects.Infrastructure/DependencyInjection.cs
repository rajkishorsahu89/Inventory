using ERP.Modules.Projects.Application;
using ERP.Modules.Projects.Application.Attachments;
using ERP.Modules.Projects.Application.Expenses;
using ERP.Modules.Projects.Application.Health;
using ERP.Modules.Projects.Application.Milestones.GetMilestones;
using ERP.Modules.Projects.Application.Notes.GetNotes;
using ERP.Modules.Projects.Application.Projects.CreateProject;
using ERP.Modules.Projects.Application.Projects.GetProjects;
using ERP.Modules.Projects.Application.Resources;
using ERP.Modules.Projects.Application.Tasks.GetTaskComments;
using ERP.Modules.Projects.Application.Tasks.GetTasks;
using ERP.Modules.Projects.Domain.Milestones;
using ERP.Modules.Projects.Domain.Notes;
using ERP.Modules.Projects.Domain.Projects;
using ERP.Modules.Projects.Domain.Tasks;
using ERP.Modules.Projects.Infrastructure.Persistence;
using ERP.Modules.Projects.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Projects.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddProjectsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ProjectsDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Erp"));
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectTaskRepository, ProjectTaskRepository>();
        services.AddScoped<IMilestoneRepository, MilestoneRepository>();
        services.AddScoped<IProjectNoteRepository, ProjectNoteRepository>();
        services.AddScoped<ITaskCommentRepository, TaskCommentRepository>();

        services.AddScoped<IProjectReadService, ProjectReadService>();
        services.AddScoped<IProjectTaskReadService, ProjectTaskReadService>();
        services.AddScoped<IMilestoneReadService, MilestoneReadService>();
        services.AddScoped<IProjectNoteReadService, ProjectNoteReadService>();
        services.AddScoped<ITaskCommentReadService, TaskCommentReadService>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProjectTimeService, ProjectTimeService>();
        services.AddScoped<IProjectExpenseService, ProjectExpenseService>();
        services.AddScoped<ITaskAttachmentStorage, LocalTaskAttachmentStorage>();
        services.AddScoped<ITaskAttachmentService, TaskAttachmentService>();
        services.AddScoped<IProjectHealthService, ProjectHealthService>();
        services.AddScoped<IResourceUtilisationService, ResourceUtilisationService>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(CreateProjectCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(CreateProjectCommand).Assembly);

        return services;
    }
}
