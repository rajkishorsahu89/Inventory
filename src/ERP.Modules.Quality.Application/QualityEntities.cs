using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Quality.Application;

public class AqlSamplingPlan : Entity
{
    public string Name { get; set; } = null!;
    public string AqlLevel { get; set; } = null!;
    public List<AqlSamplingRow> Rows { get; set; } = [];
    public DateTime CreatedAt { get; set; }

    private AqlSamplingPlan() { }

    public static AqlSamplingPlan Create(Guid tenantId, string name, string aqlLevel)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = name, AqlLevel = aqlLevel, CreatedAt = DateTime.UtcNow };
}

public class AqlSamplingRow : Entity
{
    public Guid PlanId { get; set; }
    public int LotSizeMin { get; set; }
    public int LotSizeMax { get; set; }
    public int SampleSize { get; set; }
    public int AcceptNumber { get; set; }
    public int RejectNumber { get; set; }

    private AqlSamplingRow() { }

    public static AqlSamplingRow Create(Guid tenantId, Guid planId, int lotSizeMin, int lotSizeMax, int sampleSize, int acceptNumber, int rejectNumber)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, PlanId = planId, LotSizeMin = lotSizeMin, LotSizeMax = lotSizeMax, SampleSize = sampleSize, AcceptNumber = acceptNumber, RejectNumber = rejectNumber };
}

public class InspectionTemplate : Entity
{
    public string Name { get; set; } = null!;
    public Guid? ProductId { get; set; }
    public string? ProductName { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? Instructions { get; set; }
    public List<InspectionTemplateLine> Lines { get; set; } = [];
    public DateTime CreatedAt { get; set; }

    private InspectionTemplate() { }

    public static InspectionTemplate Create(Guid tenantId, string name)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = name, CreatedAt = DateTime.UtcNow };
}

public class InspectionTemplateLine : Entity
{
    public Guid TemplateId { get; set; }
    public string CheckPoint { get; set; } = null!;
    public string? Criteria { get; set; }
    public int SortOrder { get; set; }

    private InspectionTemplateLine() { }

    public static InspectionTemplateLine Create(Guid tenantId, Guid templateId, string checkPoint, string? criteria, int sortOrder)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, TemplateId = templateId, CheckPoint = checkPoint, Criteria = criteria, SortOrder = sortOrder };
}

public class NonConformanceReport : Entity
{
    public string NcrNumber { get; set; } = null!;
    public string Source { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public Guid? InspectionId { get; set; }
    public string? ProductName { get; set; }
    public string Disposition { get; set; } = "Rework";
    public string Status { get; set; } = "Open";
    public string? AssignedTo { get; set; }
    public DateTime? DueDate { get; set; }
    public string? ClosingNotes { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    private NonConformanceReport() { }

    public static NonConformanceReport Create(Guid tenantId, string ncrNumber, string source, string title)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, NcrNumber = ncrNumber, Source = source, Title = title, CreatedAt = DateTime.UtcNow };
}

public class QualityDocument : Entity
{
    public string DocNumber { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string DocType { get; set; } = null!;
    public string Revision { get; set; } = "1.0";
    public string Status { get; set; } = "Draft";
    public DateTime? EffectiveDate { get; set; }
    public DateTime? ReviewDate { get; set; }
    public string? ApprovedBy { get; set; }
    public string? Content { get; set; }
    public string? FilePath { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    private QualityDocument() { }

    public static QualityDocument Create(Guid tenantId, string docNumber, string title, string docType, string revision)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, DocNumber = docNumber, Title = title, DocType = docType, Revision = revision, Status = "Draft", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
}
