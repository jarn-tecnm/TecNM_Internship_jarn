using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace TecNM.Research.Features.Authentication;

public sealed record CentralUser(Guid Id, string FirstNames, string PaternalLastName, string? MaternalLastName,
    string? GoogleEmail, string? MicrosoftEmail)
{
    public string FamilyName => string.Join(" ", new[] { PaternalLastName.Trim(), MaternalLastName?.Trim() }.Where(x => !string.IsNullOrEmpty(x)));
    public string PrimaryEmail => (!string.IsNullOrWhiteSpace(MicrosoftEmail) ? MicrosoftEmail : GoogleEmail)!.Trim();
    public bool IsValid()
    {
        bool Email(string? email, string domain) => email is null || email.Length == 0 ||
            (email.Length <= 320 && email == email.Trim() && !email.Any(char.IsControl)
             && MailAddress.TryCreate(email, out var address) && address.Address == email
             && string.Equals(address.Host, domain, StringComparison.OrdinalIgnoreCase));
        return Id != Guid.Empty && !string.IsNullOrWhiteSpace(FirstNames) && FirstNames.Length <= 150
            && !string.IsNullOrWhiteSpace(PaternalLastName) && FamilyName.Length <= 200
            && !(FirstNames + PaternalLastName + MaternalLastName).Any(char.IsControl)
            && (!string.IsNullOrWhiteSpace(GoogleEmail) || !string.IsNullOrWhiteSpace(MicrosoftEmail))
            && Email(GoogleEmail, "itsmva.edu.mx") && Email(MicrosoftEmail, "monclova.tecnm.mx");
    }
}
public sealed class AccessRejected(string reason) : Exception(reason) { public string Reason { get; } = reason; }
public sealed record CentralResponse(CentralUser? User);

public sealed class LoginControlClient(HttpClient http, IOptions<LoginControlOptions> settings)
{
    public async Task<CentralUser> ExchangeAsync(string code, CancellationToken ct)
    {
        var o = settings.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(o.ExchangeTimeoutSeconds));
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var outcome = "failure";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, o.ExchangeUrl)
            {
                Content = JsonContent.Create(new { moduleId = o.ModuleId, code })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.ApiKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new AccessRejected((int)response.StatusCode switch
                {
                    400 => "invalid_attempt", 403 => "access_denied", 409 => "invalid_attempt",
                    429 or >= 500 => "provider_unavailable", _ => "integration_error"
                });
            if (response.StatusCode != System.Net.HttpStatusCode.OK
                || response.Content.Headers.ContentLength > o.MaxResponseBytes)
                throw new AccessRejected("integration_error");
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new MemoryStream();
            var bytes = new byte[4096];
            int count;
            while ((count = await stream.ReadAsync(bytes, timeout.Token)) > 0)
            {
                if (buffer.Length + count > o.MaxResponseBytes) throw new AccessRejected("integration_error");
                buffer.Write(bytes, 0, count);
            }
            var data = JsonSerializer.Deserialize<CentralResponse>(buffer.ToArray(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if (data?.User is null || !data.User.IsValid()) throw new AccessRejected("integration_error");
            outcome = "success";
            return data.User;
        }
        catch (OperationCanceledException) { throw new AccessRejected("provider_unavailable"); }
        catch (HttpRequestException) { throw new AccessRejected("provider_unavailable"); }
        catch (JsonException) { throw new AccessRejected("integration_error"); }
        finally { AuthMetrics.ExchangeDuration.Record(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            new KeyValuePair<string, object?>("outcome", outcome)); }
    }
}
