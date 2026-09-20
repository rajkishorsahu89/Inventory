namespace ERP.Modules.HR.Application.EmployeeSkills;

public record EmployeeSkillDto(Guid Id, Guid EmployeeId, Guid SkillId, string SkillName, string? SkillCategory, string Proficiency, DateOnly AssignedOn);
