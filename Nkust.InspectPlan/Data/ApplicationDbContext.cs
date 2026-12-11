using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;

namespace Nkust.InspectPlan.Data
{
    /// <summary>各聚合的對應寫在自己資料夾的 XxxConfiguration；稽核與軟刪除在 AuditingInterceptor。</summary>
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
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
        }
    }
}
