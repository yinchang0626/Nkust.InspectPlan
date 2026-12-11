using System.ComponentModel.DataAnnotations;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    public record PointDefectDto(Guid DefectId, string Code, string Name);

    public record PointPhotoDto(Guid Id, string FileName, string StoragePath, int SortOrder, DateTime CreatedAt)
    {
        public static PointPhotoDto From(PointPhoto p) => new(p.Id, p.FileName, p.StoragePath, p.SortOrder, p.CreatedAt);
    }

    public record InspectionPointDto(
        Guid Id, Guid PlanSheetId, int Number, double X, double Y,
        Guid? ZoneId, string? ZoneCode, string? ZoneName, string? Note,
        IReadOnlyList<PointDefectDto> Defects, IReadOnlyList<PointPhotoDto> Photos,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt)
    {
        public static InspectionPointDto From(InspectionPoint x) => new(
            x.Id, x.PlanSheetId, x.Number, x.X, x.Y, x.ZoneId, x.ZoneCode, x.ZoneName, x.Note,
            x.Defects.Select(d => new PointDefectDto(d.DefectId, d.DefectCode, d.DefectName)).ToList(),
            x.Photos.OrderBy(p => p.SortOrder).Select(PointPhotoDto.From).ToList(),
            RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }

    public class InspectionPointInput
    {
        /// <summary>比例座標，以圖片左上角為原點，0 到 1。</summary>
        [Range(0d, 1d, ErrorMessage = "X 必須介於 0 到 1。")]
        public double X { get; set; }

        [Range(0d, 1d, ErrorMessage = "Y 必須介於 0 到 1。")]
        public double Y { get; set; }

        /// <summary>選取的區域；草稿可不填。</summary>
        public Guid? ZoneId { get; set; }

        /// <summary>選取的缺失定義；可為空。</summary>
        public List<Guid> DefectIds { get; set; } = [];

        [StringLength(InspectionPoint.NoteMaxLength, ErrorMessage = "備註不可超過 {1} 個字。")]
        public string? Note { get; set; }

        /// <summary>並行版本（Base64）。修改時必填，新增時忽略。</summary>
        public string? RowVersion { get; set; }
    }

    public class PointPhotoInput
    {
        [Required(ErrorMessage = "請提供檔名。")]
        [StringLength(PointPhoto.FileNameMaxLength, ErrorMessage = "檔名不可超過 {1} 個字。")]
        public string FileName { get; set; } = string.Empty;

        /// <summary>照片儲存位置。檔案上傳與存放方式尚未決定，暫由呼叫端提供。</summary>
        [Required(ErrorMessage = "請提供儲存位置。")]
        [StringLength(PointPhoto.StoragePathMaxLength, ErrorMessage = "儲存位置不可超過 {1} 個字。")]
        public string StoragePath { get; set; } = string.Empty;
    }
}
