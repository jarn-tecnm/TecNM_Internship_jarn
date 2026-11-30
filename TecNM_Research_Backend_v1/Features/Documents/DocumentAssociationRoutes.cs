using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Infrastructure;

namespace TecNM.Research.Features.Documents;

[Route("api/v1/projects/{ownerId:long:min(1)}/documents")]
public sealed class ProjectsDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ProjectsDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "projectId";
    protected override IQueryable<ProjectsDocuments> ForOwner(long ownerId) => Db.ProjectsDocuments.Where(row => row.ProjectId == ownerId);
    protected override ProjectsDocuments NewAssociation(long ownerId) => new() { ProjectId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = ownerId;
        await RequireProject(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/applications/{ownerId:long:min(1)}/documents")]
public sealed class ProjectsApplicationsDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ProjectsApplicationsDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "applicationId";
    protected override IQueryable<ProjectsApplicationsDocuments> ForOwner(long ownerId) => Db.ProjectsApplicationsDocuments.Where(row => row.ApplicationId == ownerId);
    protected override ProjectsApplicationsDocuments NewAssociation(long ownerId) => new() { ApplicationId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ProjectsApplications.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireProject(projectId, write, ct);
        if (write && await Db.ProjectsSubmissions.AnyAsync(s => s.ApplicationId == ownerId && s.DeletedAt == null, ct))
            throw new ApiFault(409, "Los documentos de la postulación ya están fijados por un envío.");
        return projectId;
    }
}

[Route("api/v1/budget-items/{ownerId:long:min(1)}/documents")]
public sealed class ProjectsBudgetDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ProjectsBudgetDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "budgetItemId";
    protected override IQueryable<ProjectsBudgetDocuments> ForOwner(long ownerId) => Db.ProjectsBudgetDocuments.Where(row => row.BudgetItemId == ownerId);
    protected override ProjectsBudgetDocuments NewAssociation(long ownerId) => new() { BudgetItemId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireFinancialAccess(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/funding/{ownerId:long:min(1)}/documents")]
public sealed class ProjectsFundingDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ProjectsFundingDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "fundingId";
    protected override IQueryable<ProjectsFundingDocuments> ForOwner(long ownerId) => Db.ProjectsFundingDocuments.Where(row => row.FundingId == ownerId);
    protected override ProjectsFundingDocuments NewAssociation(long ownerId) => new() { FundingId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ProjectsFunding.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireFinancialAccess(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/expenses/{ownerId:long:min(1)}/documents")]
public sealed class ProjectsExpensesDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ProjectsExpensesDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "expenseId";
    protected override IQueryable<ProjectsExpensesDocuments> ForOwner(long ownerId) => Db.ProjectsExpensesDocuments.Where(row => row.ExpenseId == ownerId);
    protected override ProjectsExpensesDocuments NewAssociation(long ownerId) => new() { ExpenseId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ProjectsExpenses.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.BudgetItem.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireFinancialAccess(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/outputs/{ownerId:long:min(1)}/documents")]
public sealed class ResearchOutputsDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ResearchOutputsDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "researchOutputId";
    protected override IQueryable<ResearchOutputsDocuments> ForOwner(long ownerId) => Db.ResearchOutputsDocuments.Where(row => row.ResearchOutputId == ownerId);
    protected override ResearchOutputsDocuments NewAssociation(long ownerId) => new() { ResearchOutputId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireProject(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/objectives/status-history/{ownerId:long:min(1)}/documents")]
public sealed class ObjectivesStatusHistoryDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ObjectivesStatusHistoryDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "statusHistoryId";
    protected override IQueryable<ObjectivesStatusHistoryDocuments> ForOwner(long ownerId) => Db.ObjectivesStatusHistoryDocuments.Where(row => row.StatusHistoryId == ownerId);
    protected override ObjectivesStatusHistoryDocuments NewAssociation(long ownerId) => new() { StatusHistoryId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ObjectivesStatusHistory.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireProject(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/milestones/status-history/{ownerId:long:min(1)}/documents")]
public sealed class MilestonesStatusHistoryDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<MilestonesStatusHistoryDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "statusHistoryId";
    protected override IQueryable<MilestonesStatusHistoryDocuments> ForOwner(long ownerId) => Db.MilestonesStatusHistoryDocuments.Where(row => row.StatusHistoryId == ownerId);
    protected override MilestonesStatusHistoryDocuments NewAssociation(long ownerId) => new() { StatusHistoryId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.MilestonesStatusHistory.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireProject(projectId, write, ct);
        return projectId;
    }
}

[Route("api/v1/activities/status-history/{ownerId:long:min(1)}/documents")]
public sealed class ActivitiesStatusHistoryDocumentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, ILocalFileStorage storage)
    : DocumentAssociationsController<ActivitiesStatusHistoryDocuments>(db, actor, access, storage)
{
    protected override string OwnerField => "statusHistoryId";
    protected override IQueryable<ActivitiesStatusHistoryDocuments> ForOwner(long ownerId) => Db.ActivitiesStatusHistoryDocuments.Where(row => row.StatusHistoryId == ownerId);
    protected override ActivitiesStatusHistoryDocuments NewAssociation(long ownerId) => new() { StatusHistoryId = ownerId };

    protected override async Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct)
    {
        var projectId = await Db.ActivitiesStatusHistory.Where(row => row.Id == ownerId && row.DeletedAt == null)
            .Select(row => (long?)row.Activity.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro propietario no disponible.");
        await RequireProject(projectId, write, ct);
        return projectId;
    }
}
