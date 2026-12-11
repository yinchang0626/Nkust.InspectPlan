using System.ComponentModel.DataAnnotations;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    public record ProjectDto(
        Guid Id, string Code, string Name, string? Address, DateOnly? InspectionDate, string? Remark,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt)
    {
        public static ProjectDto From(Project x) => new(
            x.Id, x.Code, x.Name, x.Address, x.InspectionDate, x.Remark,
            RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }

    public class ProjectInput
    {
        [Display(Name = "案件編號")]
        [Required(ErrorMessage = "請輸入案件編號。")]
        [StringLength(Project.CodeMaxLength, ErrorMessage = "案件編號不可超過 {1} 個字。")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "案件名稱")]
        [Required(ErrorMessage = "請輸入案件名稱。")]
        [StringLength(Project.NameMaxLength, ErrorMessage = "案件名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "驗屋地址")]
        [StringLength(Project.AddressMaxLength, ErrorMessage = "驗屋地址不可超過 {1} 個字。")]
        public string? Address { get; set; }

        [Display(Name = "預定驗屋日期")]
        public DateOnly? InspectionDate { get; set; }

        [Display(Name = "備註")]
        [StringLength(Project.RemarkMaxLength, ErrorMessage = "備註不可超過 {1} 個字。")]
        public string? Remark { get; set; }

        /// <summary>並行版本（Base64）。修改時必填，新增時忽略。</summary>
        public string? RowVersion { get; set; }
    }
}
