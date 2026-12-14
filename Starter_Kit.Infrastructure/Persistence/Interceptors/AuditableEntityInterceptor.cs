using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Starter_Kit.Application.Interfaces;

namespace Starter_Kit.Infrastructure.Persistence.Interceptors;

public class AuditableEntityInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
{
    private static readonly string[] CreatedOnNames = ["CreatedOn", "CreatedAt", "CreatedDate", "CreateAt", "CreateOn"];
    private static readonly string[] CreatedByNames = ["CreatedBy", "CreateBy"];
    private static readonly string[] UpdatedOnNames = ["UpdatedOn", "UpdateOn", "UpdatedAt","UpdateAt", "ModifiedOn"];
    private static readonly string[] UpdatedByNames = ["UpdatedBy", "UpdateBy", "ModifiedBy"];
    private static readonly string[] DeletedOnNames = ["DeletedOn", "DeletedAt", "DeleteOn", "DeleteAt"];
    private static readonly string[] DeletedByNames = ["DeletedBy", "DeleteBy"];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAudit(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        DateTime now = DateTime.Now;
        string user = currentUserService.UserName ?? currentUserService.UserId ?? "System";

        foreach (EntityEntry entry in context.ChangeTracker.Entries())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    SetIfMissing(entry, CreatedOnNames, now);
                    SetIfMissing(entry, CreatedByNames, user);
                    break;

                case EntityState.Modified:
                    ProtectIfExists(entry, CreatedOnNames);
                    ProtectIfExists(entry, CreatedByNames);
                    SetIfExists(entry, UpdatedOnNames, now);
                    SetIfExists(entry, UpdatedByNames, user);
                    break;

                case EntityState.Deleted:
                    PropertyEntry? deletedOn = entry.Properties.FirstOrDefault(p => DeletedOnNames.Contains(p.Metadata.Name));
                    if (deletedOn is not null)
                    {
                        entry.State = EntityState.Modified;
                        deletedOn.CurrentValue = now;
                        SetIfExists(entry, DeletedByNames, user);
                    }
                    break;
            }
        }
    }

    private static void SetIfExists(EntityEntry entry, string[] names, object? value)
    {
        PropertyEntry? prop = entry.Properties.FirstOrDefault(p => names.Contains(p.Metadata.Name));
        if (prop is not null)
        {
            prop.CurrentValue = value;
        }
    }

    private static void SetIfMissing(EntityEntry entry, string[] names, object? value)
    {
        PropertyEntry? prop = entry.Properties.FirstOrDefault(p => names.Contains(p.Metadata.Name));
        if (prop is null)
        {
            return;
        }

        bool isMissing = prop.CurrentValue is null
            || (prop.CurrentValue is DateTime dt && dt == default)
            || (prop.CurrentValue is string str && string.IsNullOrWhiteSpace(str));

        if (isMissing)
        {
            prop.CurrentValue = value;
        }
    }

    private static void ProtectIfExists(EntityEntry entry, string[] names)
    {
        PropertyEntry? prop = entry.Properties.FirstOrDefault(p => names.Contains(p.Metadata.Name));
        if (prop is not null)
        {
            prop.IsModified = false;
        }
    }
}
