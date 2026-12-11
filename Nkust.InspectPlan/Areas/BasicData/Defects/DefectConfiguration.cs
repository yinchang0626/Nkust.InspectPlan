using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    public class DefectConfiguration : IEntityTypeConfiguration<Defect>
    {
        public void Configure(EntityTypeBuilder<Defect> builder)
        {
            builder.ToTable("Defects");
            builder.ConfigureAggregateRoot();
            builder.Property(x => x.Code).HasMaxLength(Defect.CodeMaxLength).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(Defect.NameMaxLength).IsRequired();

            // 代碼唯一（包含已軟刪除資料）；大小寫與刪除後重用政策待確認。
            builder.HasIndex(x => x.Code).IsUnique();
        }
    }
}
