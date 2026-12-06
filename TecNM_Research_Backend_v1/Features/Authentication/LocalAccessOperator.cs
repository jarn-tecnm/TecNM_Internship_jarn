using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Authentication;

public static class LocalAccessOperator
{
    public static async Task RunAsync(WebApplication app, string command, string input)
    {
        var email = input.Trim().ToLowerInvariant();
        if (email.Length > 320 || !new EmailAddressAttribute().IsValid(email))
            throw new InvalidOperationException("Especifica un correo válido.");
        if (Console.IsInputRedirected)
            throw new InvalidOperationException("Ejecuta el comando desde una terminal interactiva.");
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        if (!services.GetRequiredService<IOptions<LocalLoginOptions>>().Value.Enabled)
            throw new InvalidOperationException("Habilita ResearchLocalLogin:Enabled antes de configurar credenciales.");
        var db = services.GetRequiredService<AppDbContext>();
        var accounts = services.GetRequiredService<LocalAccounts>();
        var passwords = services.GetRequiredService<LocalPassword>();
        var password = ReadPassword("Contraseña: ");
        var confirmation = ReadPassword("Confirma la contraseña: ");
        if (password != confirmation || !LocalPassword.IsAllowed(password, app.Environment.IsDevelopment()))
            throw new InvalidOperationException("Las contraseñas deben coincidir y tener al menos 15 caracteres.");

        var hash = await passwords.HashAsync(password, CancellationToken.None);
        await using var tx = await db.Database.BeginTransactionAsync();
        await DevelopmentLoginSettings.LockAccountsAsync(db, CancellationToken.None);
        var users = await accounts.ByEmail(email).OrderBy(u => u.Id).Take(2).ToListAsync();
        Users user;
        if (command == "--create-local-admin")
        {
            if (users.Count != 0) throw new InvalidOperationException("El correo ya existe. Usa --set-local-password para una cuenta existente.");
            var role = await db.CRoles.SingleOrDefaultAsync(r => r.Code == "administrator" && r.IsActive && r.DeletedAt == null)
                ?? throw new InvalidOperationException("La base de datos requiere el rol administrator.");
            if (await db.Set<LocalCredential>().AnyAsync(c => db.UsersRoles.Any(r => r.UserId == c.Id && r.RoleId == role.Id &&
                r.IsActive && r.DeletedAt == null && db.Users.Any(u => u.Id == c.Id && u.IsActive && u.DeletedAt == null))))
                throw new InvalidOperationException("Ya existe un administrador local activo.");
            user = new Users { IdentityProvider = LocalAccounts.Provider, ExternalSubject = Guid.NewGuid().ToString("D"),
                Email = email, GivenName = "Administración", FamilyName = "de Investigación", IsActive = true };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.UsersRoles.Add(new() { UserId = user.Id, RoleId = role.Id, IsActive = true });
            await db.SaveChangesAsync();
        }
        else
        {
            if (users.Count != 1 || !users[0].IsActive || (users[0].IdentityProvider == DevelopmentLoginSettings.IdentityProvider &&
                 users[0].ExternalSubject == DevelopmentLoginSettings.BootstrapSubject))
                throw new InvalidOperationException("Se requiere una cuenta activa con ese correo único.");
            user = users[0];
        }

        await accounts.LockAsync(user.Id, CancellationToken.None);
        await accounts.SavePasswordAsync(user.Id, hash, CancellationToken.None);
        await tx.CommitAsync();
        Console.WriteLine("Credencial local guardada.");
    }

    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        var password = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
            if (!char.IsControl(key.KeyChar) && password.Length < 257) password.Append(key.KeyChar);
        }
        Console.WriteLine();
        return password.ToString();
    }
}
