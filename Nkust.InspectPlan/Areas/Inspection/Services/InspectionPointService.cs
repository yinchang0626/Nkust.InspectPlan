using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.Inspection.Models;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Services
{
    public record PointDefectDto(Guid DefectId, string Code, string Name);

    public record PointPhotoDto(Guid Id, string FileName, string StoragePath, int SortOrder, DateTime CreatedAt);

    public record InspectionPointDto(
        Guid Id, Guid PlanSheetId, int Number, double X, double Y,
        Guid? ZoneId, string? ZoneCode, string? ZoneName, string? Note,
        IReadOnlyList<PointDefectDto> Defects, IReadOnlyList<PointPhotoDto> Photos,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt);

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

    /// <summary>
    /// 標記點 CRUD。只能操作登入者驗屋廠商（經由平面圖、案件）的標記點。
    /// 區域與缺失定義在「新選取」時保存當下的代碼與名稱快照；未變更的選取保留原快照。
    /// 顯示編號由系統給定：該圖面曾用過的最大編號加一（含已刪除），所以刪除後不重用。
    /// </summary>
    public class InspectionPointService(ApplicationDbContext db, PlanSheetService sheets, CurrentCompany company)
    {
        public const string ZoneNotFoundMessage = "選取的區域不存在。";
        public const string DefectNotFoundMessage = "選取的缺失定義不存在。";

        public async Task<ServiceResult<IReadOnlyList<InspectionPointDto>>> ListBySheetAsync(Guid planSheetId)
        {
            var sheet = await sheets.FindAsync(planSheetId, tracking: false);
            if (!sheet.Succeeded)
            {
                return sheet.As<IReadOnlyList<InspectionPointDto>>();
            }

            var points = await db.InspectionPoints.AsNoTracking()
                .Where(x => x.PlanSheetId == planSheetId)
                .OrderBy(x => x.Number)
                .ToListAsync();
            return ServiceResult<IReadOnlyList<InspectionPointDto>>.Ok(points.Select(ToDto).ToList());
        }

        public async Task<ServiceResult<InspectionPointDto>> GetAsync(Guid id)
        {
            var found = await FindAsync(id, tracking: false);
            return found.Succeeded ? ToDto(found.Value!) : found.As<InspectionPointDto>();
        }

        public async Task<ServiceResult<InspectionPointDto>> CreateAsync(Guid planSheetId, InspectionPointInput input)
        {
            var sheet = await sheets.FindAsync(planSheetId, tracking: false);
            if (!sheet.Succeeded)
            {
                return sheet.As<InspectionPointDto>();
            }

            var lastNumber = await db.InspectionPoints.IgnoreQueryFilters()
                .Where(x => x.PlanSheetId == planSheetId)
                .MaxAsync(x => (int?)x.Number) ?? 0;

            var point = new InspectionPoint(planSheetId, lastNumber + 1, input.X, input.Y);
            var applied = await ApplyAsync(point, input);
            if (!applied.Succeeded)
            {
                return applied.As<InspectionPointDto>();
            }

            db.InspectionPoints.Add(point);
            var saved = await Persistence.SaveAsync(db);
            return saved.Succeeded ? ToDto(point) : saved.As<InspectionPointDto>();
        }

        public async Task<ServiceResult<InspectionPointDto>> UpdateAsync(Guid id, InspectionPointInput input)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found.As<InspectionPointDto>();
            }

            var point = found.Value!;
            if (!Persistence.TryApplyRowVersion(db, point, input.RowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage).As<InspectionPointDto>();
            }

            point.MoveTo(input.X, input.Y);
            var applied = await ApplyAsync(point, input);
            if (!applied.Succeeded)
            {
                db.ChangeTracker.Clear();
                return applied.As<InspectionPointDto>();
            }

            // 只改了缺失或照片（子資料表）時，標記點本身的 rowversion 不會變；強制標記為已修改，
            // 讓並行檢查與修改時間都涵蓋整個標記點。
            db.Entry(point).State = EntityState.Modified;
            var saved = await Persistence.SaveAsync(db);
            return saved.Succeeded ? ToDto(point) : saved.As<InspectionPointDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersion)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found;
            }

            if (!Persistence.TryApplyRowVersion(db, found.Value!, rowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage);
            }

            db.InspectionPoints.Remove(found.Value!);
            return await Persistence.SaveAsync(db);
        }

        public async Task<ServiceResult<PointPhotoDto>> AddPhotoAsync(Guid pointId, PointPhotoInput input)
        {
            var found = await FindAsync(pointId, tracking: true);
            if (!found.Succeeded)
            {
                return found.As<PointPhotoDto>();
            }

            var photo = found.Value!.AddPhoto(input.FileName, input.StoragePath);
            var saved = await Persistence.SaveAsync(db);
            return saved.Succeeded ? ToDto(photo) : saved.As<PointPhotoDto>();
        }

        public async Task<ServiceResult> RemovePhotoAsync(Guid pointId, Guid photoId)
        {
            var found = await FindAsync(pointId, tracking: true);
            if (!found.Succeeded)
            {
                return found;
            }

            if (found.Value!.Photos.All(p => p.Id != photoId))
            {
                return ServiceResult.NotFound();
            }

            found.Value!.RemovePhoto(photoId);
            return await Persistence.SaveAsync(db);
        }

        /// <summary>套用區域、缺失與備註。只對新選取的項目讀取目前名稱作為快照。</summary>
        private async Task<ServiceResult> ApplyAsync(InspectionPoint point, InspectionPointInput input)
        {
            if (input.ZoneId is null)
            {
                point.ClearZone();
            }
            else if (input.ZoneId != point.ZoneId)
            {
                var zone = await db.Zones.AsNoTracking().FirstOrDefaultAsync(z => z.Id == input.ZoneId);
                if (zone is null)
                {
                    return ServiceResult.Invalid(nameof(InspectionPointInput.ZoneId), ZoneNotFoundMessage);
                }

                point.SetZone(zone.Id, zone.Code, zone.Name);
            }

            var wanted = input.DefectIds.Distinct().ToList();
            var newIds = wanted.Where(id => point.Defects.All(d => d.DefectId != id)).ToList();
            var newDefects = await db.Defects.AsNoTracking().Where(d => newIds.Contains(d.Id)).ToListAsync();
            if (newDefects.Count != newIds.Count)
            {
                return ServiceResult.Invalid(nameof(InspectionPointInput.DefectIds), DefectNotFoundMessage);
            }

            foreach (var removed in point.Defects.Where(d => !wanted.Contains(d.DefectId)).Select(d => d.DefectId).ToList())
            {
                point.RemoveDefect(removed);
            }

            foreach (var defect in newDefects)
            {
                point.AddDefect(defect.Id, defect.Code, defect.Name);
            }

            point.SetNote(input.Note);
            return ServiceResult.Ok();
        }

        /// <summary>找出屬於登入者驗屋廠商（經由平面圖、案件）的標記點。</summary>
        private async Task<ServiceResult<InspectionPoint>> FindAsync(Guid id, bool tracking)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<InspectionPoint>();
            }

            var query = tracking ? db.InspectionPoints : db.InspectionPoints.AsNoTracking();
            var point = await query
                .Where(x => x.Id == id && db.PlanSheets.Any(s => s.Id == x.PlanSheetId
                    && db.Projects.Any(p => p.Id == s.ProjectId && p.CompanyRoleId == companyId.Value)))
                .FirstOrDefaultAsync();
            return point is null ? ServiceResult.NotFound().As<InspectionPoint>() : point;
        }

        private static InspectionPointDto ToDto(InspectionPoint x) => new(
            x.Id, x.PlanSheetId, x.Number, x.X, x.Y, x.ZoneId, x.ZoneCode, x.ZoneName, x.Note,
            x.Defects.Select(d => new PointDefectDto(d.DefectId, d.DefectCode, d.DefectName)).ToList(),
            x.Photos.OrderBy(p => p.SortOrder).Select(ToDto).ToList(),
            Persistence.ToRowVersionString(x.RowVersion), x.CreatedAt, x.UpdatedAt);

        private static PointPhotoDto ToDto(PointPhoto p) => new(p.Id, p.FileName, p.StoragePath, p.SortOrder, p.CreatedAt);
    }
}
