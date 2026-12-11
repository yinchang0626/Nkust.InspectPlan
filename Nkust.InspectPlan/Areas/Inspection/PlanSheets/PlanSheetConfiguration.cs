using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    public class PlanSheetConfiguration : IEntityTypeConfiguration<PlanSheet>
    {
        public void Configure(EntityTypeBuilder<PlanSheet> builder)
        {
            builder.ToTable("PlanSheets");
            builder.ConfigureAggregateRoot();
            builder.Property(x => x.Name).HasMaxLength(PlanSheet.NameMaxLength).IsRequired();
            builder.Property(x => x.ImagePath).HasMaxLength(PlanSheet.ImagePathMaxLength).IsRequired();

            // 跨聚合只存 Id；刪除案件不連帶刪除平面圖。
            builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
