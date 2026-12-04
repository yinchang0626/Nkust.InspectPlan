using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Areas.BasicData.Data
{
    internal static class OptionConfiguration
    {
        public static void Configure<T>(EntityTypeBuilder<T> builder, string table) where T : OptionAggregateRoot
        {
            builder.ToTable(table);
            builder.Property(x => x.Code).HasMaxLength(OptionAggregateRoot.CodeMaxLength).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(OptionAggregateRoot.NameMaxLength).IsRequired();

            // 代碼在各自清單內唯一（包含已軟刪除資料）；大小寫與刪除後重用政策待確認。
            builder.HasIndex(x => x.Code).IsUnique();
        }
    }

    public class DefectConfiguration : IEntityTypeConfiguration<Defect>
    {
        public void Configure(EntityTypeBuilder<Defect> builder) => OptionConfiguration.Configure(builder, "Defects");
    }

    public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
    {
        public void Configure(EntityTypeBuilder<Zone> builder) => OptionConfiguration.Configure(builder, "Zones");
    }
}
