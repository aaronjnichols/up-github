using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.Models;

public partial class UnifiedPlatformDataContext
{
    private readonly ICurrentUserService? _currentUserService;

    public UnifiedPlatformDataContext(
        DbContextOptions<UnifiedPlatformDataContext> options,
        ICurrentUserService? currentUserService = null)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is IModel && (e.State == EntityState.Added || e.State == EntityState.Modified));

        var currentUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = _currentUserService?.GetCurrentUser() ?? "System";

        foreach (var entry in entries)
        {
            var model = (IModel)entry.Entity;
            model.ModifiedUtc = currentUtc;
            model.ModifiedBy = currentUser;

            if (entry.State == EntityState.Added)
            {
                model.CreatedUtc = currentUtc;
                model.CreatedBy = currentUser;
            }

            if (entry.State == EntityState.Modified)
            {
                // Preserve original CreatedUtc and CreatedBy
                model.CreatedUtc = entry.OriginalValues.GetValue<long>(nameof(IModel.CreatedUtc));
                model.CreatedBy = entry.OriginalValues.GetValue<string>(nameof(IModel.CreatedBy)) ?? "System";
            }
        }
    }
}
