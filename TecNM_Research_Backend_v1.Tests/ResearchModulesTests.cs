using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TecNM.Research.Entities;
using Xunit;

namespace TecNM.Research.Tests;

public sealed class ResearchModulesTests(AuthTestApp app) : IClassFixture<AuthTestApp>
{
    [Fact]
    public async Task AdministratorCreatesProjectPlanDocumentsAndFrozenSubmission()
    {
        app.Reset();
        app.EnableStatusChanges = true;
        using var browser = app.Browser();
        await Login(browser);
        var input = await app.Database(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.ExternalSubject == app.Central.User.Id.ToString("D"));
            var role = await db.CRoles.SingleAsync(r => r.Code == "administrator");
            db.UsersRoles.Add(new UsersRoles { UserId = user.Id, RoleId = role.Id, IsActive = true });
            if (role.Code == "administrator")
                await db.Set<UserSession>().Where(s => s.UserId == user.Id && s.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(row => row.SecondFactorVerified, true));
            await db.SaveChangesAsync();
            return new
            {
                UserId = user.Id,
                OrganizationId = await db.COrganizations.Select(o => o.Id).FirstAsync(),
                CurrencyId = await db.CCurrencies.Select(c => c.Id).FirstAsync(),
                ResearcherRoleId = await db.CResearchersRoles.Select(r => r.Id).FirstAsync(),
                BudgetCategoryId = await db.CBudgetCategories.Select(b => b.Id).FirstAsync(),
                DocumentId = await db.Documents.Where(d => d.IsActive && d.DeletedAt == null && d.DocumentType.Code == "protocol").Select(d => d.Id).FirstAsync(),
                AuthorityDocumentId = await db.Documents.Where(d => d.IsActive && d.DeletedAt == null && d.DocumentType.Code == "academic_authorization")
                    .Select(d => d.Id).FirstAsync(),
                CommitteeRoleId = await db.CCommitteeRoles.Where(r => r.Code == "president").Select(r => r.Id).SingleAsync(),
                OutcomeId = await db.CReviewOutcomes.Where(r => r.Code == "approved").Select(r => r.Id).SingleAsync(),
                DecisionStatusId = await db.CAcademicAuthorizationStatuses.Where(r => r.Code == "authorized").Select(r => r.Id).SingleAsync(),
                ActivityStatusId = await db.CActivityStatuses.Where(r => r.Code == "in_progress").Select(r => r.Id).SingleAsync()
            };
        });
        var token = (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var options = await browser.GetAsync("/api/v1/reference-data/researcher-roles/options");
        await Verify(options, HttpStatusCode.OK);
        var researcher = await Create(browser, token, "/api/v1/researchers", new { input.UserId });
        var researcherId = researcher.GetProperty("id").GetInt64();
        var project = await Create(browser, token, "/api/v1/projects", new
        {
            ReferenceCode = Guid.NewGuid().ToString("N"), Title = "Proyecto de prueba", input.OrganizationId, input.CurrencyId,
            IsManagedInPlatform = true, StartsOn = today, EndsOn = today.AddDays(30),
            InitialLead = new { ResearcherId = researcherId, input.ResearcherRoleId, StartsOn = today, ChangeReason = "Designación inicial" }
        });
        var projectId = project.GetProperty("id").GetInt64();
        var root = $"/api/v1/projects/{projectId}";
        await Verify(await browser.GetAsync(root), HttpStatusCode.OK);
        await Verify(await browser.GetAsync(root + "/summary"), HttpStatusCode.OK);
        await Verify(await browser.GetAsync(root + "/current-status"), HttpStatusCode.OK);
        using var workbook = await browser.GetAsync($"/api/v1/exports/projects?format=xlsx&search={project.GetProperty("referenceCode").GetString()}");
        await Verify(workbook, HttpStatusCode.OK);
        Assert.Equal(new byte[] { 80, 75 }, (await workbook.Content.ReadAsByteArrayAsync())[..2]);
        using var pdf = await browser.GetAsync($"/api/v1/exports/projects?format=pdf&search={project.GetProperty("referenceCode").GetString()}");
        await Verify(pdf, HttpStatusCode.OK);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString((await pdf.Content.ReadAsByteArrayAsync())[..4]));
        var objective = await Create(browser, token, root + "/objectives", new { ObjectiveType = "general", Description = "Objetivo" });
        var milestone = await Create(browser, token, $"/api/v1/objectives/{objective.GetProperty("id").GetInt64()}/milestones",
            new { Title = "Hito", DueOn = today.AddDays(5) });
        var activity = await Create(browser, token, $"/api/v1/milestones/{milestone.GetProperty("id").GetInt64()}/activities",
            new { Title = "Actividad", StartsOn = today, EndsOn = today.AddDays(1) });
        var activityId = activity.GetProperty("id").GetInt64();
        var status = await Create(browser, token, $"/api/v1/activities/{activityId}/status-history",
            new { StatusId = input.ActivityStatusId, CompletionPercentage = 25, Reason = "Avance de prueba",
                Documents = new[] { new { input.DocumentId, Title = "Evidencia" } } });
        await Verify(await browser.GetAsync($"/api/v1/activities/status-history/{status.GetProperty("id").GetInt64()}/documents"), HttpStatusCode.OK);
        await Verify(await browser.GetAsync(root + "/work-plan"), HttpStatusCode.OK);

        await Create(browser, token, root + "/budget-items", new { input.BudgetCategoryId, Description = "Material", Quantity = 2, UnitCost = 10 });
        var totals = await browser.GetFromJsonAsync<JsonElement>(root + "/financial-summary");
        Assert.Equal(20m, totals.GetProperty("budgetTotal").GetDecimal());
        var original = await Create(browser, token, root + "/documents", new { input.DocumentId, Title = "Protocolo" });
        var committee = await Create(browser, token, "/api/v1/committees", new { Name = "Comité de prueba", StartsOn = today });
        var committeeId = committee.GetProperty("id").GetInt64();
        var member = await Create(browser, token, $"/api/v1/committees/{committeeId}/members",
            new { input.UserId, input.CommitteeRoleId, StartsOn = today });
        var submission = await Create(browser, token, root + "/submissions", new { CommitteeId = committeeId });
        var sid = submission.GetProperty("id").GetInt64();
        var v2 = await Create(browser, token, root + "/documents", new { input.DocumentId, Title = "Protocolo" });
        Assert.Equal(2, v2.GetProperty("versionNumber").GetInt32());
        var manifest = await browser.GetFromJsonAsync<JsonElement>($"/api/v1/submissions/{sid}/documents");
        Assert.Equal(original.GetProperty("id").GetInt64(),
            manifest.GetProperty("items")[0].GetProperty("projectDocumentId").GetInt64());
        var snapshot = await browser.GetFromJsonAsync<JsonElement>($"/api/v1/submissions/{sid}/snapshot");
        Assert.Equal("Proyecto de prueba", snapshot.GetProperty("project").GetProperty("title").GetString());
        Assert.DoesNotContain("storage_key", snapshot.GetRawText());
        await Create(browser, token, root + "/documents", new { DocumentId = input.AuthorityDocumentId, Title = "Oficio" });
        var decisionRoute = $"/api/v1/submissions/{sid}/academic-decisions";
        var decision = new { StatusId = input.DecisionStatusId, Rationale = "Autorización con oficio", DocumentId = input.AuthorityDocumentId };
        await Verify(await Send(browser, token, HttpMethod.Post, decisionRoute, decision), HttpStatusCode.Forbidden);
        await app.Database(async db =>
        {
            var authority = await db.CRoles.Where(r => r.Code == "academic_authority").Select(r => r.Id).SingleAsync();
            db.UsersRoles.Add(new UsersRoles { UserId = input.UserId, RoleId = authority, IsActive = true });
            return await db.SaveChangesAsync();
        });
        await Create(browser, token, decisionRoute, decision);
        await Verify(await browser.GetAsync(decisionRoute + "/current"), HttpStatusCode.OK);
        var review = await Create(browser, token, $"/api/v1/submissions/{sid}/reviews",
            new { CommitteeMemberId = member.GetProperty("id").GetInt64() });
        var reviewRoute = $"/api/v1/reviews/{review.GetProperty("id").GetInt64()}";
        await Verify(await Send(browser, token, HttpMethod.Post, reviewRoute + "/complete", new { input.OutcomeId, Assessment = "Revisado" }), HttpStatusCode.OK);
        await Verify(await Send(browser, token, HttpMethod.Put, reviewRoute, new { Assessment = "No se puede cambiar" }), HttpStatusCode.Conflict);
        await Verify(await browser.GetAsync($"/api/v1/audit-logs?projectId={projectId}"), HttpStatusCode.OK);

        app.Reset();
        using var stranger = app.Browser();
        await Login(stranger);
        await Verify(await stranger.GetAsync(root), HttpStatusCode.NotFound);
        await Verify(await stranger.GetAsync("/api/v1/exports/projects?format=xlsx"), HttpStatusCode.Forbidden);
        await Verify(await stranger.GetAsync("/api/v1/public/projects/" + projectId), HttpStatusCode.NotFound);
        await Verify(await stranger.GetAsync($"/api/v1/submissions/{sid}/snapshot"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ResearcherMaintainsOwnAcademicProfileAndFiltersLines()
    {
        app.Reset();
        using var browser = app.Browser();
        await Login(browser);
        var inputs = await app.Database(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.ExternalSubject == app.Central.User.Id.ToString("D"));
            var role = await db.CRoles.SingleAsync(r => r.Code == "researcher");
            var researcher = new Researchers { UserId = user.Id, IsActive = true };
            db.Researchers.Add(researcher);
            db.UsersRoles.Add(new UsersRoles { UserId = user.Id, RoleId = role.Id, IsActive = true });
            if (role.Code == "administrator")
                await db.Set<UserSession>().Where(s => s.UserId == user.Id && s.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(row => row.SecondFactorVerified, true));
            await db.SaveChangesAsync();
            return new
            {
                researcher.Id,
                OrganizationId = await db.COrganizations.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(),
                DegreeLevelId = await db.CDegreeLevels.Where(x => x.IsActive).Select(x => x.Id).FirstAsync(),
                Line = await db.CResearchLines.Where(x => x.IsActive)
                    .Select(x => new { x.Id, x.Code, x.AcademicFieldId, FieldName = x.AcademicField.Name }).FirstAsync()
            };
        });

        var token = (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;
        var root = $"/api/v1/researchers/{inputs.Id}";
        var start = new DateOnly(2024, 1, 1);
        var organization = await Create(browser, token, root + "/organizations", new { inputs.OrganizationId, StartsOn = start });
        var organizationRoute = root + "/organizations/" + organization.GetProperty("id").GetInt64();
        await Verify(await Send(browser, token, HttpMethod.Patch, organizationRoute + "/active", new { IsActive = false }), HttpStatusCode.NoContent);
        var organizations = await browser.GetFromJsonAsync<JsonElement>(root + "/organizations");
        Assert.False(organizations.GetProperty("items")[0].GetProperty("isActive").GetBoolean());
        await Verify(await Send(browser, token, HttpMethod.Patch, organizationRoute + "/active", new { IsActive = true }), HttpStatusCode.NoContent);
        var reactivated = await browser.GetFromJsonAsync<JsonElement>(organizationRoute);
        Assert.True(reactivated.GetProperty("isActive").GetBoolean());
        Assert.Equal("2024-01-01", reactivated.GetProperty("startsOn").GetString());

        var degree = await Create(browser, token, root + "/degrees",
            new { inputs.DegreeLevelId, DegreeTitle = "Maestría", InstitutionName = "TecNM" });
        using var degreeUpdate = await Send(browser, token, HttpMethod.Put, root + "/degrees/" + degree.GetProperty("id").GetInt64(),
            new { inputs.DegreeLevelId, DegreeTitle = "Maestría corregida", InstitutionName = "TecNM" });
        await Verify(degreeUpdate, HttpStatusCode.OK);
        Assert.Equal("Maestría corregida", (await degreeUpdate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("degreeTitle").GetString());

        var experience = await Create(browser, token, root + "/experiences",
            new { OrganizationName = "TecNM", PositionTitle = "Docente", StartsOn = start });
        using var experienceUpdate = await Send(browser, token, HttpMethod.Put, root + "/experiences/" + experience.GetProperty("id").GetInt64(),
            new { OrganizationName = "TecNM", PositionTitle = "Docente de tiempo completo", StartsOn = start });
        await Verify(experienceUpdate, HttpStatusCode.OK);
        Assert.Equal("Docente de tiempo completo", (await experienceUpdate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("positionTitle").GetString());

        var options = $"/api/v1/reference-data/research-lines/options?search={Uri.EscapeDataString(inputs.Line.Code)}";
        var matching = await browser.GetFromJsonAsync<JsonElement>(options + $"&academicFieldId={inputs.Line.AcademicFieldId}");
        Assert.Contains(matching.GetProperty("items").EnumerateArray(), row => row.GetProperty("id").GetInt64() == inputs.Line.Id);
        var otherField = await browser.GetFromJsonAsync<JsonElement>(options + $"&academicFieldId={long.MaxValue}");
        Assert.Empty(otherField.GetProperty("items").EnumerateArray());

        var lines = root + "/research-lines";
        var body = new { ResearchLineId = inputs.Line.Id };
        var association = await Create(browser, token, lines, body);
        await Verify(await Send(browser, token, HttpMethod.Post, lines, body), HttpStatusCode.Conflict);
        var filtered = await browser.GetFromJsonAsync<JsonElement>(lines +
            $"?academicFieldId={inputs.Line.AcademicFieldId}&search={Uri.EscapeDataString(inputs.Line.FieldName)}");
        Assert.Single(filtered.GetProperty("items").EnumerateArray());
        var associationRoute = lines + "/" + association.GetProperty("id").GetInt64();
        await Verify(await Send(browser, token, HttpMethod.Delete, associationRoute, new { }), HttpStatusCode.NoContent);
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement>(lines)).GetProperty("items").EnumerateArray());
        await Create(browser, token, lines, body);

        app.Reset();
        using var stranger = app.Browser();
        await Login(stranger);
        var strangerToken = (await stranger.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;
        await Verify(await Send(stranger, strangerToken, HttpMethod.Patch, organizationRoute + "/active", new { IsActive = false }),
            HttpStatusCode.Forbidden);
        await Verify(await Send(stranger, strangerToken, HttpMethod.Post, lines, body), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdministratorManagesAllCatalogsAndKeepsAuditAndHistoricalLabels()
    {
        const string root = "/api/v1/catalogs";
        app.Reset();
        app.EnableStatusChanges = true;
        using var browser = app.Browser();
        await Verify(await browser.GetAsync(root), HttpStatusCode.Unauthorized);
        await Login(browser);
        await Verify(await browser.GetAsync(root), HttpStatusCode.Forbidden);
        var token = (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;
        await Verify(await Send(browser, token, HttpMethod.Post, root + "/document-types", new { Code = "denied", Name = "Denegado" }),
            HttpStatusCode.Forbidden);

        var inputs = await app.Database(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.ExternalSubject == app.Central.User.Id.ToString("D"));
            var role = await db.CRoles.SingleAsync(r => r.Code == "administrator");
            db.UsersRoles.Add(new UsersRoles { UserId = user.Id, RoleId = role.Id, IsActive = true });
            if (role.Code == "administrator")
                await db.Set<UserSession>().Where(s => s.UserId == user.Id && s.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(row => row.SecondFactorVerified, true));
            await db.SaveChangesAsync();
            return new
            {
                UserId = user.Id,
                AdministratorRoleId = role.Id,
                OrganizationTypeId = await db.COrganizationTypes.OrderBy(o => o.Id).Select(o => o.Id).FirstAsync(),
                OrganizationId = await db.COrganizations.OrderBy(o => o.Id).Select(o => o.Id).FirstAsync(),
                FieldId = await db.CAcademicFields.OrderBy(o => o.Id).Select(o => o.Id).FirstAsync()
            };
        });

        var catalogs = await browser.GetFromJsonAsync<JsonElement>(root);
        Assert.Equal(24, catalogs.GetArrayLength());
        var marker = Guid.NewGuid().ToString("N")[..10];
        foreach (var metadata in catalogs.EnumerateArray())
        {
            var key = metadata.GetProperty("key").GetString()!;
            var path = root + "/" + key;
            await Verify(await browser.GetAsync(path), HttpStatusCode.OK);
            var relatedId = key switch
            {
                "organizations" => inputs.OrganizationTypeId,
                "academic-programs" => inputs.OrganizationId,
                "research-lines" => inputs.FieldId,
                _ => (long?)null
            };
            var code = key == "currencies" ? "ZQX" : "test-" + marker;
            var name = "Nombre inicial " + marker;
            var row = await Create(browser, token, path, new
            {
                Code = code, Name = name, RelatedId = relatedId, CountryCode = key == "organizations" ? "MX" : null
            });
            var id = row.GetProperty("id").GetInt64();
            var recordPath = path + "/" + id;
            if (key == "document-types")
            {
                await Verify(await Send(browser, token, HttpMethod.Put, recordPath + "/name", new { Name = "No cambia", Code = "invalid" }),
                    HttpStatusCode.BadRequest);
                await Verify(await Send(browser, token, HttpMethod.Post, path, new { Code = code.ToUpperInvariant(), Name = "Duplicado" }),
                    HttpStatusCode.Conflict);
            }
            await Verify(await Send(browser, token, HttpMethod.Put, recordPath + "/name", new { Name = "Nombre corregido " + marker }),
                HttpStatusCode.NoContent);
            await Verify(await Send(browser, token, HttpMethod.Patch, recordPath + "/deactivate", new { }), HttpStatusCode.NoContent);
            var inactive = await browser.GetFromJsonAsync<JsonElement>(path + "?isActive=false&search=" + code);
            var result = Assert.Single(inactive.GetProperty("items").EnumerateArray());
            Assert.Equal(id, result.GetProperty("id").GetInt64());
            Assert.Equal(row.GetProperty("code").GetString(), result.GetProperty("code").GetString());
            Assert.False(result.GetProperty("isActive").GetBoolean());
            if (key != "document-types") continue;

            await Verify(await Send(browser, token, HttpMethod.Patch, recordPath + "/deactivate", new { }), HttpStatusCode.NoContent);
            var options = await browser.GetFromJsonAsync<JsonElement>("/api/v1/reference-data/document-types/options?search=" + code);
            Assert.Empty(options.GetProperty("items").EnumerateArray());
            var labels = await browser.GetFromJsonAsync<JsonElement>("/api/v1/reference-data/document-types/labels?ids=" + id);
            Assert.Equal("Nombre corregido " + marker, labels[0].GetProperty("label").GetString());
        }

        await Verify(await Send(browser, token, HttpMethod.Post, root + "/research-lines", new { Code = "bad-parent", Name = "Línea", RelatedId = long.MaxValue }),
            HttpStatusCode.BadRequest);
        await Verify(await Send(browser, token, HttpMethod.Patch, $"{root}/roles/{inputs.AdministratorRoleId}/deactivate", new { }),
            HttpStatusCode.Conflict);

        var audit = await app.Database(db => db.AuditLogs.AsNoTracking().Where(log => log.ActorUserId == inputs.UserId)
            .OrderBy(log => log.Id).ToListAsync());
        Assert.Equal(24 * 3, audit.Count);
        var fileAudit = audit.Where(log => log.EntitySchema == "files" && log.EntityTable == "c_document_types").ToArray();
        Assert.Equal(new[] { "create", "rename", "deactivate" }, fileAudit.Select(log => log.Action));
        using var detail = JsonDocument.Parse(fileAudit[1].Details);
        Assert.Equal("Nombre inicial " + marker, detail.RootElement.GetProperty("before").GetProperty("name").GetString());
        Assert.Equal("Nombre corregido " + marker, detail.RootElement.GetProperty("after").GetProperty("name").GetString());
        Assert.All(fileAudit, log => Assert.False(string.IsNullOrEmpty(log.RequestId)));
    }

    [Fact]
    public async Task CatalogPresentationSupportsSortingAndKeepsTheAdministratorKey()
    {
        app.Reset();
        using var browser = app.Browser();
        await Login(browser);
        var administrator = await app.Database(async db =>
        {
            var user = await db.Users.SingleAsync(u => u.ExternalSubject == app.Central.User.Id.ToString("D"));
            var role = await db.CRoles.SingleAsync(r => r.Code == "administrator");
            db.UsersRoles.Add(new UsersRoles { UserId = user.Id, RoleId = role.Id, IsActive = true });
            await db.Set<UserSession>().Where(s => s.UserId == user.Id && s.RevokedAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(session => session.SecondFactorVerified, true));
            var profile = new Researchers { UserId = user.Id, IsActive = true };
            db.Researchers.Add(profile);
            await db.SaveChangesAsync();
            return new { UserId = user.Id, RoleId = role.Id, ResearcherId = profile.Id, role.Name, role.DisplayOrder };
        });
        var token = (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;
        var marker = "SORT-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        const string catalog = "/api/v1/catalogs/funding-sources";
        await Create(browser, token, catalog, new { Code = marker + "-A", Name = "Zeta", DisplayOrder = 8 });
        var earlier = await Create(browser, token, catalog, new { Code = marker + "-B", Name = "Alfa", DisplayOrder = 2 });
        var filter = catalog + "?pageSize=1&search=" + marker;
        var defaults = await browser.GetFromJsonAsync<JsonElement>(filter);
        Assert.Equal(marker + "-B", defaults.GetProperty("items")[0].GetProperty("code").GetString());
        var sorted = await browser.GetFromJsonAsync<JsonElement>(filter + "&sortBy=code");
        Assert.Equal(marker + "-A", sorted.GetProperty("items")[0].GetProperty("code").GetString());
        var second = await browser.GetFromJsonAsync<JsonElement>(filter + "&sortBy=displayOrder&sortDescending=true&pageNumber=2");
        Assert.Equal(earlier.GetProperty("id").GetInt64(), second.GetProperty("items")[0].GetProperty("id").GetInt64());

        var rolePath = "/api/v1/catalogs/roles/" + administrator.RoleId;
        try
        {
            await Verify(await Send(browser, token, HttpMethod.Put, rolePath,
                new { Code = marker.ToLowerInvariant(), administrator.Name, DisplayOrder = 15 }), HttpStatusCode.NoContent);
            var updated = await browser.GetFromJsonAsync<JsonElement>(rolePath);
            Assert.Equal(marker, updated.GetProperty("code").GetString());
            Assert.Equal(15, updated.GetProperty("displayOrder").GetInt32());
            var me = (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/me")).GetProperty("user");
            Assert.Contains(me.GetProperty("roles").EnumerateArray(), role => role.GetString() == "administrator");
            Assert.Equal(administrator.ResearcherId, me.GetProperty("researcherId").GetInt64());
            var audit = await app.Database(db => db.AuditLogs.Where(log => log.ActorUserId == administrator.UserId
                && log.EntityTable == "c_roles" && log.Action == "update").Select(log => log.Details).SingleAsync());
            using var details = JsonDocument.Parse(audit);
            Assert.Equal(marker, details.RootElement.GetProperty("after").GetProperty("code").GetString());
            Assert.Equal(15, details.RootElement.GetProperty("after").GetProperty("displayOrder").GetInt32());
            await Verify(await browser.GetAsync("/api/v1/users?sortBy=familyName"), HttpStatusCode.OK);
            await Verify(await browser.GetAsync("/api/v1/document-templates?sortBy=versionNumber"), HttpStatusCode.OK);
        }
        finally
        {
            await app.Database(db => db.CRoles.Where(role => role.Id == administrator.RoleId)
                .ExecuteUpdateAsync(set => set.SetProperty(role => EF.Property<string?>(role, "DisplayCode"), (string?)null)
                    .SetProperty(role => role.DisplayOrder, administrator.DisplayOrder)));
        }
    }

    private static async Task Login(HttpClient browser)
    {
        var start = await browser.GetAsync("/api/v1/session/logincontrol?ticket=" + new string('1', 64));
        await Verify(start, HttpStatusCode.Found);
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        await Verify(await browser.GetAsync("/api/v1/session/logincontrol?code=" + new string('2', 64) + "&state=" + state),
            HttpStatusCode.SeeOther);
    }

    private static async Task<JsonElement> Create(HttpClient browser, string token, string route, object body)
    {
        using var response = await Send(browser, token, HttpMethod.Post, route, body);
        await Verify(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);
        await Verify(await browser.GetAsync(response.Headers.Location), HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<HttpResponseMessage> Send(HttpClient browser, string token, HttpMethod method, string route, object body)
    {
        using var request = new HttpRequestMessage(method, route) { Content = JsonContent.Create(body) };
        request.Headers.Add("Origin", AuthTestApp.Origin);
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await browser.SendAsync(request);
    }

    private static async Task Verify(HttpResponseMessage response, HttpStatusCode expected) =>
        Assert.True(response.StatusCode == expected, $"{response.RequestMessage?.RequestUri}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
}
