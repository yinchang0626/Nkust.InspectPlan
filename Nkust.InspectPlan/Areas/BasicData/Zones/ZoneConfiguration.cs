using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
    {
        public void Configure(EntityTypeBuilder<Zone> builder)
        {
            builder.ToTable("Zones");
            builder.ConfigureAggregateRoot();
            builder.Property(x => x.Code).HasMaxLength(Zone.CodeMaxLength).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(Zone.NameMaxLength).IsRequired();

            // 代碼唯一（包含已軟刪除資料）；大小寫與刪除後重用政策待確認。
            builder.HasIndex(x => x.Code).IsUnique();
        }
    }
}
