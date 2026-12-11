using System.ComponentModel.DataAnnotations;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    public record PlanSheetDto(
        Guid Id, Guid ProjectId, string Name, string ImagePath, int ImageWidth, int ImageHeight,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt)
    {
        public static PlanSheetDto From(PlanSheet x) => new(
            x.Id, x.ProjectId, x.Name, x.ImagePath, x.ImageWidth, x.ImageHeight,
            RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }

    public class PlanSheetCreateInput
    {
        [Display(Name = "圖面名稱")]
        [Required(ErrorMessage = "請輸入圖面名稱。")]
        [StringLength(PlanSheet.NameMaxLength, ErrorMessage = "圖面名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        /// <summary>圖檔儲存位置。檔案上傳與存放方式尚未決定，暫由呼叫端提供。</summary>
        [Display(Name = "圖檔位置")]
        [Required(ErrorMessage = "請提供圖檔位置。")]
        [StringLength(PlanSheet.ImagePathMaxLength, ErrorMessage = "圖檔位置不可超過 {1} 個字。")]
        public string ImagePath { get; set; } = string.Empty;

        [Display(Name = "圖面寬度")]
        [Range(1, int.MaxValue, ErrorMessage = "圖面寬度必須大於 0。")]
        public int ImageWidth { get; set; }

        [Display(Name = "圖面高度")]
        [Range(1, int.MaxValue, ErrorMessage = "圖面高度必須大於 0。")]
        public int ImageHeight { get; set; }
    }

    /// <summary>平面圖目前只能改名；更換底圖會影響既有標記點座標，規則未定，不提供。</summary>
    public class PlanSheetUpdateInput
    {
        [Display(Name = "圖面名稱")]
        [Required(ErrorMessage = "請輸入圖面名稱。")]
        [StringLength(PlanSheet.NameMaxLength, ErrorMessage = "圖面名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        public string? RowVersion { get; set; }
    }
}
