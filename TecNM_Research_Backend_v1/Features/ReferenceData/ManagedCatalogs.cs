using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ReferenceData;

internal static class ManagedCatalogs
{
    public const string AuthorizationDocumentCode = "academic_authorization";

    private const string Academic = "Académicos";
    private const string Projects = "Proyectos y seguimiento";
    private const string Reviews = "Evaluación";
    private const string Security = "Acceso";
    private const string Files = "Convocatorias y documentos";

    public static IReadOnlyDictionary<string, ManagedCatalog> All { get; } = new ManagedCatalog[]
    {
        new ManagedCatalog<COrganizationTypes>(new("organization-types", "Tipos de organización", Academic)),
        new ManagedCatalog<COrganizations>(new("organizations", "Organizaciones", Academic,
            new("organization-types", "Tipo de organización"), HasCountry: true),
            (id, country) => new() { OrganizationTypeId = id!.Value, CountryCode = country! }),
        new ManagedCatalog<CAcademicPrograms>(new("academic-programs", "Programas académicos", Academic,
            new("organizations", "Organización")), (id, _) => new() { OrganizationId = id!.Value }),
        new ManagedCatalog<CAcademicFields>(new("academic-fields", "Campos académicos", Academic)),
        new ManagedCatalog<CResearchLines>(new("research-lines", "Líneas de investigación", Academic,
            new("academic-fields", "Campo académico")), (id, _) => new() { AcademicFieldId = id!.Value }),
        new ManagedCatalog<CDegreeLevels>(new("degree-levels", "Grados académicos", Academic)),
        new ManagedCatalog<CAcademicGroupLevels>(new("academic-group-levels", "Niveles de cuerpos académicos", Academic)),
        new ManagedCatalog<CCallTypes>(new("call-types", "Tipos de convocatoria", Files)),
        new ManagedCatalog<CDocumentTypes>(new("document-types", "Tipos de archivo", Files,
            new("document-templates", "Plantilla (opcional)", Required: false)), (id, _) => new() { TemplateId = id },
            requiredCodes: [AuthorizationDocumentCode], hasSystemCode: true),
        new ManagedCatalog<CCurrencies>(new("currencies", "Monedas", Projects, CodeLength: 3)),
        new ManagedCatalog<CBudgetCategories>(new("budget-categories", "Rubros de presupuesto", Projects)),
        new ManagedCatalog<CFundingSources>(new("funding-sources", "Fuentes de financiamiento", Projects)),
        new ManagedCatalog<CResearchersRoles>(new("researcher-roles", "Roles de investigadores", Projects)),
        new ManagedCatalog<CProjectStatuses>(new("project-statuses", "Estados de proyectos", Projects)),
        new ManagedCatalog<CObjectiveStatuses>(new("objective-statuses", "Estados de objetivos", Projects)),
        new ManagedCatalog<CMilestoneStatuses>(new("milestone-statuses", "Estados de hitos", Projects)),
        new ManagedCatalog<CActivityStatuses>(new("activity-statuses", "Estados de actividades", Projects)),
        new ManagedCatalog<CResearchOutputsTypes>(new("output-types", "Tipos de producto de investigación", Projects)),
        new ManagedCatalog<CCommitteeRoles>(new("committee-roles", "Roles de comité", Reviews)),
        new ManagedCatalog<CReviewOutcomes>(new("review-outcomes", "Resultados de dictamen", Reviews)),
        new ManagedCatalog<CReviewStatuses>(new("review-statuses", "Estados de dictamen", Reviews),
            requiredCodes: ["pending", "completed"], hasSystemCode: true),
        new ManagedCatalog<CAcademicAuthorizationStatuses>(new("academic-authorization-statuses", "Estados de autorización académica", Reviews), hasSystemCode: true),
        new ManagedCatalog<CRoles>(new("roles", "Roles de acceso", Security), requiredCodes: ["administrator"], hasSystemCode: true),
        new ManagedCatalog<CPermissions>(new("permissions", "Permisos de acceso", Security), hasSystemCode: true),
    }.ToDictionary(catalog => catalog.Metadata.Key, StringComparer.Ordinal);

    public static ManagedCatalog Get(string key) => All.TryGetValue(key, out var catalog)
        ? catalog
        : throw new ApiFault(404, "Catálogo no disponible.");
}

internal static class CatalogReferences
{
    public static async Task ValidateAsync(AppDbContext db, CatalogReference? reference, long? id, CancellationToken ct)
    {
        if (id is null)
        {
            if (reference?.Required == true)
                throw new ApiFault(400, $"Selecciona una opción en {reference.Label}.");
            return;
        }

        if (reference is null)
            throw new ApiFault(400, "Este catálogo no requiere un registro relacionado.");

        if (reference.Catalog == "document-templates")
        {
            var code = await db.CDocumentTemplates.Where(row => row.Id == id).Select(row => row.Code).SingleOrDefaultAsync(ct);
            if (code is null)
                throw new ApiFault(400, "La plantilla no existe.");
            // Mismo bloqueo que usa el servicio de versionado de plantillas.
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({code}, 0))", ct);
            if (!await db.CDocumentTemplates.AnyAsync(row => row.Id == id && row.Code == code && row.IsCurrent && row.IsActive && row.DeletedAt == null, ct))
                throw new ApiFault(400, "Selecciona una plantilla activa y vigente.");
            return;
        }

        await CatalogAudit.LockAsync(db, reference.Catalog, ct);
        if (!await ManagedCatalogs.Get(reference.Catalog).Rows(db).AnyAsync(row => row.Id == id && row.IsActive, ct))
            throw new ApiFault(400, "El registro relacionado debe estar activo.");
    }
}
