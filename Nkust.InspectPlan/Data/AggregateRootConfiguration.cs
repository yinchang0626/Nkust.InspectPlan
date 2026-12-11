using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Domain;

namespace Nkust.InspectPlan.Data
{
    /// <summary>
    /// 聚合根技術欄位（主鍵、稽核、並行版本、軟刪除）的對應。
    /// 每個聚合的 IEntityTypeConfiguration 必須自己明確呼叫一次，不靠反射自動套用。
    /// </summary>
    public static class AggregateRootConfiguration
    {
        public const int UserIdMaxLength = 450;

        public static EntityTypeBuilder<T> ConfigureAggregateRoot<T>(this EntityTypeBuilder<T> builder) where T : AggregateRoot
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.CreatedBy).HasMaxLength(UserIdMaxLength);
            builder.Property(x => x.UpdatedBy).HasMaxLength(UserIdMaxLength);
            builder.Property(x => x.DeletedBy).HasMaxLength(UserIdMaxLength);
            builder.Property(x => x.RowVersion).IsRowVersion();

            // 軟刪除：查詢預設排除已刪除資料，需要時用 IgnoreQueryFilters()。
            builder.HasQueryFilter(x => !x.IsDeleted);
            return builder;
        }
    }
}
