using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Authentication;

public sealed class LocalIdentity(AppDbContext db, IOptions<ResearchAccessOptions> settings, AuthEvents events, TimeProvider clock)
{
    // Se ejecuta dentro de la transacción local del receptor. No modifica roles/perfiles.
    public async Task<Users> ResolveAsync(CentralUser central, Guid correlation, CancellationToken ct)
    {
        var provider = settings.Value.IdentityProvider;
        var subject = central.Id.ToString("D");
        var user = await db.Users.SingleOrDefaultAsync(u => u.IdentityProvider == provider && u.ExternalSubject == subject, ct);
        if (user is not null && (!user.IsActive || user.DeletedAt != null)) throw new AccessRejected("local_account_disabled");
        var now = clock.GetUtcNow().UtcDateTime;
        if (user is null)
        {
            if (!settings.Value.ProvisionUsers) throw new AccessRejected("access_denied");
            var emails = new[] { central.GoogleEmail, central.MicrosoftEmail }.Where(x => !string.IsNullOrEmpty(x)).Select(x => x!.ToLowerInvariant()).ToArray();
            if (await db.Users.AnyAsync(u => emails.Contains(u.Email.ToLower()), ct)) throw new AccessRejected("identity_conflict");
            user = new Users { IdentityProvider = provider, ExternalSubject = subject, Email = central.PrimaryEmail,
                GivenName = central.FirstNames.Trim(), FamilyName = central.FamilyName, IsActive = true, IsVisible = true,
                CreatedAt = now, UpdatedAt = now };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            events.Add("identity_created", "success", correlation, user.Id);
        }
        else if (user.Email != central.PrimaryEmail || user.GivenName != central.FirstNames.Trim() || user.FamilyName != central.FamilyName)
        {
            user.Email = central.PrimaryEmail; user.GivenName = central.FirstNames.Trim(); user.FamilyName = central.FamilyName;
            user.UpdatedAt = now; user.UpdatedBy = user.Id;
        }
        return user;
    }
}
