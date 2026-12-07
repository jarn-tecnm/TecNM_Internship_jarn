using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TecNM.Research.Entities;

namespace TecNM.Research.Data;

// Mapeos separados del scaffold: no editar AppDbContext.cs para agregar comportamiento.
public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        foreach (var catalog in new[] { typeof(CRoles), typeof(CPermissions), typeof(CReviewStatuses),
            typeof(CAcademicAuthorizationStatuses), typeof(CDocumentTypes) })
            modelBuilder.Entity(catalog).Property<string>("DisplayCode").HasColumnName("display_code").HasMaxLength(80);

        // El esquema de Research usa is_active en tablas y vistas.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            if (entity.FindProperty("IsActive") is { } active) active.SetColumnName("is_active");
        Map<LoginAttempt>(modelBuilder, "login_attempts");
        Map<UserSession>(modelBuilder, "user_sessions");
        Map<AuthEvent>(modelBuilder, "auth_events");
        Map<LocalCredential>(modelBuilder, "local_credentials");
        Map<LocalAccessChallenge>(modelBuilder, "local_access_challenges");
        modelBuilder.Entity<LocalCredential>().Property(x => x.Id).ValueGeneratedNever();
        modelBuilder.Entity<LocalCredential>().HasOne<Users>().WithOne().HasForeignKey<LocalCredential>(x => x.Id);
        modelBuilder.Entity<LocalAccessChallenge>().HasOne<Users>().WithMany().HasForeignKey(x => x.UserId);
        modelBuilder.Entity<LocalAccessChallenge>().HasIndex(x => new { x.UserId, x.Purpose }).IsUnique();
        modelBuilder.Entity<LocalAccessChallenge>().HasIndex(x => x.ExpiresAt);
        modelBuilder.Entity<LoginAttempt>().HasIndex(x => x.StateHash).IsUnique();
        modelBuilder.Entity<LoginAttempt>().HasOne<Users>().WithMany().HasForeignKey(x => x.InitiatingUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LoginAttempt>().HasOne<Users>().WithMany().HasForeignKey(x => x.ResolvedUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserSession>().HasIndex(x => x.SourceAttemptId).IsUnique();
        modelBuilder.Entity<UserSession>().HasOne<Users>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserSession>().HasOne<LoginAttempt>().WithMany().HasForeignKey(x => x.SourceAttemptId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AuthEvent>().HasOne<Users>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AuthEvent>().Property(x => x.Id).ValueGeneratedOnAdd();
    }
    private static void Map<T>(ModelBuilder builder, string table) where T : class
    {
        var entity = builder.Entity<T>().ToTable(table, "access");
        entity.HasKey("Id");
        foreach (var property in typeof(T).GetProperties())
            entity.Property(property.Name).HasColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
    }
}
