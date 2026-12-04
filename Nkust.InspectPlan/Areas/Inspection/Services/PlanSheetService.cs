using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.Inspection.Models;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Services
{
    public record PlanSheetDto(
        Guid Id, Guid ProjectId, string Name, string ImagePath, int ImageWidth, int ImageHeight,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt);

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

    /// <summary>平面圖 CRUD。只能操作登入者驗屋廠商案件下的平面圖；仍有標記點的平面圖不能刪除。</summary>
    public class PlanSheetService(ApplicationDbContext db, ProjectService projects, CurrentCompany company)
    {
        public const string HasPointsMessage = "平面圖上還有標記點，請先刪除標記點。";

        public async Task<ServiceResult<IReadOnlyList<PlanSheetDto>>> ListByProjectAsync(Guid projectId)
        {
            var project = await projects.FindAsync(projectId, tracking: false);
            if (!project.Succeeded)
            {
                return project.As<IReadOnlyList<PlanSheetDto>>();
            }

            var sheets = await db.PlanSheets.AsNoTracking()
                .Where(x => x.ProjectId == projectId)
                .OrderBy(x => x.CreatedAt)
                .ToListAsync();
            return ServiceResult<IReadOnlyList<PlanSheetDto>>.Ok(sheets.Select(ToDto).ToList());
        }

        public async Task<ServiceResult<PlanSheetDto>> GetAsync(Guid id)
        {
            var found = await FindAsync(id, tracking: false);
            return found.Succeeded ? ToDto(found.Value!) : found.As<PlanSheetDto>();
        }

        public async Task<ServiceResult<PlanSheetDto>> CreateAsync(Guid projectId, PlanSheetCreateInput input)
        {
            var project = await projects.FindAsync(projectId, tracking: false);
            if (!project.Succeeded)
            {
                return project.As<PlanSheetDto>();
            }

            var sheet = new PlanSheet(projectId, input.Name, input.ImagePath, input.ImageWidth, input.ImageHeight);
            db.PlanSheets.Add(sheet);
            var saved = await Persistence.SaveAsync(db);
            return saved.Succeeded ? ToDto(sheet) : saved.As<PlanSheetDto>();
        }

        public async Task<ServiceResult<PlanSheetDto>> UpdateAsync(Guid id, PlanSheetUpdateInput input)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found.As<PlanSheetDto>();
            }

            if (!Persistence.TryApplyRowVersion(db, found.Value!, input.RowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage).As<PlanSheetDto>();
            }

            found.Value!.Rename(input.Name);
            var saved = await Persistence.SaveAsync(db);
            return saved.Succeeded ? ToDto(found.Value!) : saved.As<PlanSheetDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersion)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found;
            }

            if (await db.InspectionPoints.AnyAsync(x => x.PlanSheetId == id))
            {
                return ServiceResult.Conflict(HasPointsMessage);
            }

            if (!Persistence.TryApplyRowVersion(db, found.Value!, rowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage);
            }

            db.PlanSheets.Remove(found.Value!);
            return await Persistence.SaveAsync(db);
        }

        /// <summary>找出屬於登入者驗屋廠商（經由案件）的平面圖。</summary>
        internal async Task<ServiceResult<PlanSheet>> FindAsync(Guid id, bool tracking)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PlanSheet>();
            }

            var query = tracking ? db.PlanSheets : db.PlanSheets.AsNoTracking();
            var sheet = await query
                .Where(x => x.Id == id && db.Projects.Any(p => p.Id == x.ProjectId && p.CompanyRoleId == companyId.Value))
                .FirstOrDefaultAsync();
            return sheet is null ? ServiceResult.NotFound().As<PlanSheet>() : sheet;
        }

        private static PlanSheetDto ToDto(PlanSheet x) => new(
            x.Id, x.ProjectId, x.Name, x.ImagePath, x.ImageWidth, x.ImageHeight,
            Persistence.ToRowVersionString(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }
}
