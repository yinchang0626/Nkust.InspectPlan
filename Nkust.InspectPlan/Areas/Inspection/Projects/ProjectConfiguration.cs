using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.ToTable("Projects");
            builder.ConfigureAggregateRoot();
            builder.Property(x => x.CompanyRoleId).HasMaxLength(Project.CompanyRoleIdMaxLength).IsRequired();
            builder.Property(x => x.Code).HasMaxLength(Project.CodeMaxLength).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
            builder.Property(x => x.Address).HasMaxLength(Project.AddressMaxLength);
            builder.Property(x => x.Remark).HasMaxLength(Project.RemarkMaxLength);

            // 同一驗屋廠商內案件編號唯一，包含已軟刪除案件；同時防止併發新增相同編號。
            builder.HasIndex(x => new { x.CompanyRoleId, x.Code }).IsUnique();

            builder.HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.CompanyRoleId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
