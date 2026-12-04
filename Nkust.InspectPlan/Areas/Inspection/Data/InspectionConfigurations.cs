using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity;
using Nkust.InspectPlan.Areas.BasicData.Models;
using Nkust.InspectPlan.Areas.Inspection.Models;

namespace Nkust.InspectPlan.Areas.Inspection.Data
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.ToTable("Projects");
            builder.Property(x => x.CompanyRoleId).HasMaxLength(450).IsRequired();
            builder.Property(x => x.Code).HasMaxLength(Project.CodeMaxLength).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
            builder.Property(x => x.Address).HasMaxLength(Project.AddressMaxLength);
            builder.Property(x => x.Remark).HasMaxLength(Project.RemarkMaxLength);

            // 同一驗屋廠商內案件編號唯一，包含已軟刪除案件；同時防止併發新增相同編號。
            builder.HasIndex(x => new { x.CompanyRoleId, x.Code }).IsUnique();

            builder.HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.CompanyRoleId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PlanSheetConfiguration : IEntityTypeConfiguration<PlanSheet>
    {
        public void Configure(EntityTypeBuilder<PlanSheet> builder)
        {
            builder.ToTable("PlanSheets");
            builder.Property(x => x.Name).HasMaxLength(PlanSheet.NameMaxLength).IsRequired();
            builder.Property(x => x.ImagePath).HasMaxLength(PlanSheet.ImagePathMaxLength).IsRequired();

            // 跨聚合只存 Id；刪除案件不連帶刪除平面圖。
            builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class InspectionPointConfiguration : IEntityTypeConfiguration<InspectionPoint>
    {
        public void Configure(EntityTypeBuilder<InspectionPoint> builder)
        {
            builder.ToTable("InspectionPoints");
            builder.Property(x => x.ZoneCode).HasMaxLength(Zone.CodeMaxLength);
            builder.Property(x => x.ZoneName).HasMaxLength(Zone.NameMaxLength);
            builder.Property(x => x.Note).HasMaxLength(InspectionPoint.NoteMaxLength);

            // 編號重用規則待確認，先建一般索引，不設唯一。
            builder.HasIndex(x => new { x.PlanSheetId, x.Number });

            builder.HasOne<PlanSheet>().WithMany().HasForeignKey(x => x.PlanSheetId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Zone>().WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);

            builder.OwnsMany(x => x.Defects, defects =>
            {
                defects.ToTable("InspectionPointDefects");
                defects.WithOwner().HasForeignKey("InspectionPointId");
                defects.HasKey("InspectionPointId", nameof(PointDefect.DefectId));
                defects.Property(x => x.DefectCode).HasMaxLength(Defect.CodeMaxLength).IsRequired();
                defects.Property(x => x.DefectName).HasMaxLength(Defect.NameMaxLength).IsRequired();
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
