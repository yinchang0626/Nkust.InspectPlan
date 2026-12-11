using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    public class InspectionPointConfiguration : IEntityTypeConfiguration<InspectionPoint>
    {
        public void Configure(EntityTypeBuilder<InspectionPoint> builder)
        {
            builder.ToTable("InspectionPoints");
            builder.ConfigureAggregateRoot();
            builder.Property(x => x.ZoneCode).HasMaxLength(InspectionPoint.SnapshotCodeMaxLength);
            builder.Property(x => x.ZoneName).HasMaxLength(InspectionPoint.SnapshotNameMaxLength);
            builder.Property(x => x.Note).HasMaxLength(InspectionPoint.NoteMaxLength);

            // 編號由平面圖配給且不重用；為保留既有資料彈性，先建一般索引，不設唯一。
            builder.HasIndex(x => new { x.PlanSheetId, x.Number });

            // 跨聚合只存 Id；外鍵只為資料完整性，刪除一律 Restrict。
            builder.HasOne<PlanSheet>().WithMany().HasForeignKey(x => x.PlanSheetId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Zone>().WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);

            builder.OwnsMany(x => x.Defects, defects =>
            {
                defects.ToTable("InspectionPointDefects");
                defects.WithOwner().HasForeignKey("InspectionPointId");
                defects.HasKey("InspectionPointId", nameof(PointDefect.DefectId));
                defects.Property(x => x.DefectCode).HasMaxLength(InspectionPoint.SnapshotCodeMaxLength).IsRequired();
                defects.Property(x => x.DefectName).HasMaxLength(InspectionPoint.SnapshotNameMaxLength).IsRequired();
                defects.HasOne<Defect>().WithMany().HasForeignKey(x => x.DefectId).OnDelete(DeleteBehavior.Restrict);
            });
            builder.Navigation(x => x.Defects).HasField("_defects");

            builder.OwnsMany(x => x.Photos, photos =>
            {
                photos.ToTable("InspectionPointPhotos");
                photos.WithOwner().HasForeignKey("InspectionPointId");
                photos.HasKey(x => x.Id);
                photos.Property(x => x.Id).ValueGeneratedNever();
                photos.Property(x => x.FileName).HasMaxLength(PointPhoto.FileNameMaxLength).IsRequired();
                photos.Property(x => x.StoragePath).HasMaxLength(PointPhoto.StoragePathMaxLength).IsRequired();
            });
            builder.Navigation(x => x.Photos).HasField("_photos");
        }
    }
}
