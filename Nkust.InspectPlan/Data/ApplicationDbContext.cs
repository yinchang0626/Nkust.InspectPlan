using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Areas.Inspection.Models;
using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IHttpContextAccessor? httpContextAccessor = null) : IdentityDbContext(options)
    {
        // BasicData
        public DbSet<Defect> Defects => Set<Defect>();
        public DbSet<Zone> Zones => Set<Zone>();

        // Inspection
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<PlanSheet> PlanSheets => Set<PlanSheet>();
        public DbSet<InspectionPoint> InspectionPoints => Set<InspectionPoint>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            foreach (var entityType in builder.Model.GetEntityTypes()
                .Where(t => typeof(AggregateRoot).IsAssignableFrom(t.ClrType) && t.BaseType is null))
            {
                var entity = builder.Entity(entityType.ClrType);
                entity.HasKey(nameof(AggregateRoot.Id));
                entity.Property(nameof(AggregateRoot.Id)).ValueGeneratedNever();
                entity.Property(nameof(AggregateRoot.CreatedBy)).HasMaxLength(450);
                entity.Property(nameof(AggregateRoot.UpdatedBy)).HasMaxLength(450);
                entity.Property(nameof(AggregateRoot.DeletedBy)).HasMaxLength(450);
                entity.Property(nameof(AggregateRoot.RowVersion)).IsRowVersion();

                // 軟刪除：查詢預設排除已刪除資料，需要時用 IgnoreQueryFilters()。
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var filter = Expression.Lambda(
                    Expression.Not(Expression.Property(parameter, nameof(AggregateRoot.IsDeleted))),
                    parameter);
                entity.HasQueryFilter(filter);
            }
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyAuditAndSoftDelete();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyAuditAndSoftDelete();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void ApplyAuditAndSoftDelete()
        {
            var now = DateTime.UtcNow;
            var userId = httpContextAccessor?.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

            foreach (var entry in ChangeTracker.Entries<AggregateRoot>().ToList())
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
                                var childEntry = Entry(child);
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
