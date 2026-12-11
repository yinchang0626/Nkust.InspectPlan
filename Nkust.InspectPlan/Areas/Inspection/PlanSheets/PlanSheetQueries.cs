using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    /// <summary>平面圖的讀取：只看得到登入者驗屋廠商案件下的平面圖，直接投影成 DTO。</summary>
    public class PlanSheetQueries(ApplicationDbContext db, CurrentCompany company)
    {
        public async Task<ServiceResult<IReadOnlyList<PlanSheetDto>>> ListByProjectAsync(Guid projectId)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<IReadOnlyList<PlanSheetDto>>();
            }

            if (!await db.Projects.AnyAsync(p => p.Id == projectId && p.CompanyRoleId == companyId.Value))
            {
                return ServiceResult.NotFound().As<IReadOnlyList<PlanSheetDto>>();
            }

            var sheets = await db.PlanSheets.AsNoTracking()
                .Where(x => x.ProjectId == projectId)
                .OrderBy(x => x.CreatedAt)
                .Select(x => new PlanSheetDto(
                    x.Id, x.ProjectId, x.Name, x.ImagePath, x.ImageWidth, x.ImageHeight,
                    RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .ToListAsync();
            return ServiceResult<IReadOnlyList<PlanSheetDto>>.Ok(sheets);
        }

        public async Task<ServiceResult<PlanSheetDto>> GetAsync(Guid id)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PlanSheetDto>();
            }

            var dto = await db.PlanSheets.AsNoTracking()
                .Where(x => x.Id == id && db.Projects.Any(p => p.Id == x.ProjectId && p.CompanyRoleId == companyId.Value))
                .Select(x => new PlanSheetDto(
                    x.Id, x.ProjectId, x.Name, x.ImagePath, x.ImageWidth, x.ImageHeight,
                    RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .FirstOrDefaultAsync();
            return dto is null ? ServiceResult.NotFound().As<PlanSheetDto>() : dto;
        }
    }
}
