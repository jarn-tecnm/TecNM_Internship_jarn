using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using MiniExcel = MiniExcelLibs.MiniExcel;
using PdfSharp.Fonts;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Features.ProjectManagement;

namespace TecNM.Research.Features.Operations;

[ApiController]
[Route("api/v1/exports/projects")]
public sealed class ProjectExportsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access,
    IConfiguration configuration) : ResearchRecordsController(db, actor, access)
{
    private const int MaximumRows = 10_000;
    private static readonly string[] Headers = ["Referencia", "Título", "Organización", "Inicio", "Término", "Modalidad", "Estado", "Responsable"];

    [HttpGet]
    public async Task<IActionResult> Export([FromQuery] ExportProjectsQuery query, CancellationToken ct)
    {
        var profile = await Access.GetAsync(ct);
        if (!profile.Permissions.Contains("reports.export") || (query.IncludeDeleted && !profile.Administrator))
            throw new ApiFault(403, "Se requiere permiso de exportación.");

        var projects = ProjectsController.Filter(await ReadableProjects(ct), query);
        var rows = await projects.OrderBy(p => p.DisplayOrder).ThenBy(p => p.ReferenceCode).ThenBy(p => p.Title).ThenBy(p => p.Id).Take(MaximumRows + 1)
            .Select(p => new ExportProject(p.ReferenceCode, p.Title, p.Organization.Name, p.StartsOn, p.EndsOn,
                p.IsManagedInPlatform, p.ProjectsStatusHistory.Where(h => h.IsActive && h.DeletedAt == null)
                    .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id).Select(h => h.Status.Name).FirstOrDefault(),
                Db.ProjectsLeads.Where(l => l.ProjectResearcher.ProjectId == p.Id && l.IsCurrent && l.IsActive && l.DeletedAt == null)
                    .Select(l => l.ProjectResearcher.Researcher.User.FamilyName + " " + l.ProjectResearcher.Researcher.User.GivenName)
                    .FirstOrDefault())).ToArrayAsync(ct);
        if (rows.Length > MaximumRows) throw new ApiFault(400, "Reduce la búsqueda a un máximo de 10 000 proyectos.");

        using var stream = new MemoryStream();
        if (query.Format == "xlsx")
        {
            var sheet = rows.Select(row => Headers.Zip(Cells(row)).ToDictionary(pair => pair.First, pair => (object)SafeCell(pair.Second))).ToArray();
            if (sheet.Length == 0)
                sheet = [Headers.ToDictionary(key => key, _ => (object)"")];
            MiniExcel.SaveAs(stream, sheet);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "proyectos.xlsx");
        }

        ResearchReportFont.Configure(configuration["ResearchReports:PdfFontPath"]);
        var document = new Document();
        document.Styles["Normal"]!.Font.Name = ResearchReportFont.Family;
        document.Styles["Normal"]!.Font.Size = Unit.FromPoint(8);
        var section = document.AddSection();
        section.PageSetup.Orientation = Orientation.Landscape;
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
        section.AddParagraph("Proyectos de Investigación · TecNM Monclova");
        var table = section.AddTable();
        table.Borders.Width = Unit.FromPoint(0.3);
        foreach (var width in new[] { 3.1, 6.0, 3.7, 2.0, 2.0, 2.0, 2.3, 4.0 })
            table.AddColumn(Unit.FromCentimeter(width));
        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Shading.Color = Colors.LightGray;
        for (var i = 0; i < Headers.Length; i++) header.Cells[i].AddParagraph(Headers[i]);
        foreach (var project in rows)
        {
            ct.ThrowIfCancellationRequested();
            var row = table.AddRow();
            var values = Cells(project);
            for (var i = 0; i < values.Length; i++) row.Cells[i].AddParagraph(values[i]);
        }
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(stream, closeStream: false);
        return File(stream.ToArray(), "application/pdf", "proyectos.pdf");
    }

    private static string[] Cells(ExportProject row) =>
    [
        row.ReferenceCode, row.Title, row.Organization,
        row.StartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        row.EndsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        row.Managed ? "Gestión interna" : "Antecedente", row.Status ?? "", row.Lead ?? ""
    ];

    private static string SafeCell(string value) => value.TrimStart() is [('=' or '+' or '-' or '@'), ..] ? "'" + value : value;

    private sealed record ExportProject(string ReferenceCode, string Title, string Organization, DateOnly StartsOn,
        DateOnly EndsOn, bool Managed, string? Status, string? Lead);
}

public sealed class ExportProjectsQuery : ProjectsQuery
{
    [Required, RegularExpression("^(xlsx|pdf)$")] public string Format { get; init; } = "";
}

internal sealed class ResearchReportFont(byte[] font) : IFontResolver
{
    public const string Family = "ResearchReport";
    private static readonly object Gate = new();

    public static void Configure(string? configuredPath)
    {
        lock (Gate)
        {
            if (GlobalFontSettings.FontResolver is ResearchReportFont) return;
            var path = !string.IsNullOrWhiteSpace(configuredPath) ? configuredPath : new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/TTF/DejaVuSans.ttf",
                "/System/Library/Fonts/Supplemental/Arial.ttf"
            }.FirstOrDefault(System.IO.File.Exists);
            if (path is null || !System.IO.File.Exists(path))
                throw new ApiFault(503, "Configura ResearchReports:PdfFontPath con una fuente TrueType legible.");
            GlobalFontSettings.FontResolver = new ResearchReportFont(System.IO.File.ReadAllBytes(path));
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(Family);
    public byte[] GetFont(string faceName) => font;
}
