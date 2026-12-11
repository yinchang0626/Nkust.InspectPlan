using System.ComponentModel.DataAnnotations;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    public record DefectDto(Guid Id, string Code, string Name, string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt)
    {
        public static DefectDto From(Defect x) =>
            new(x.Id, x.Code, x.Name, RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }

    public class DefectInput
    {
        [Display(Name = "代碼")]
        [Required(ErrorMessage = "請輸入代碼。")]
        [StringLength(Defect.CodeMaxLength, ErrorMessage = "代碼不可超過 {1} 個字。")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "名稱")]
        [Required(ErrorMessage = "請輸入名稱。")]
        [StringLength(Defect.NameMaxLength, ErrorMessage = "名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        /// <summary>並行版本（Base64）。修改時必填，新增時忽略。</summary>
        public string? RowVersion { get; set; }
    }
}
