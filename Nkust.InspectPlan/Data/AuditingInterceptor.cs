using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Data
{
    /// <summary>儲存前填入聚合根的稽核欄位，並把刪除改成軟刪除。</summary>
    public class AuditingInterceptor(IHttpContextAccessor httpContextAccessor) : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Apply(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Apply(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void Apply(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            var now = DateTime.UtcNow;
            var userId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

            foreach (var entry in context.ChangeTracker.Entries<AggregateRoot>().ToList())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.CreatedBy = userId;
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        entry.Entity.UpdatedBy = userId;
                        break;

                    case EntityState.Deleted:
                        entry.State = EntityState.Modified;
                        entry.Entity.IsDeleted = true;
                        entry.Entity.DeletedAt = now;
                        entry.Entity.DeletedBy = userId;

                        // 軟刪除時保留子實體（缺失、照片），不讓 EF 一併刪除。
                        foreach (var collection in entry.Collections)
                        {
                            foreach (var child in collection.CurrentValue?.Cast<object>() ?? [])
                            {
                                var childEntry = context.Entry(child);
                                if (childEntry.State == EntityState.Deleted)
                                {
                                    childEntry.State = EntityState.Unchanged;
                                }
                            }
                        }

                        break;
                }
            }
        }
    }
}
