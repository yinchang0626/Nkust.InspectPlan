using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>標記點的讀取：只看得到登入者驗屋廠商（經由平面圖、案件）的標記點，直接投影成 DTO。</summary>
    public class InspectionPointQueries(ApplicationDbContext db, CurrentCompany company)
    {
        public async Task<ServiceResult<IReadOnlyList<InspectionPointDto>>> ListBySheetAsync(Guid planSheetId)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<IReadOnlyList<InspectionPointDto>>();
            }

            var sheetVisible = await db.PlanSheets.AnyAsync(s => s.Id == planSheetId
                && db.Projects.Any(p => p.Id == s.ProjectId && p.CompanyRoleId == companyId.Value));
            if (!sheetVisible)
            {
                return ServiceResult.NotFound().As<IReadOnlyList<InspectionPointDto>>();
            }

            var points = await Project(db.InspectionPoints.AsNoTracking().Where(x => x.PlanSheetId == planSheetId).OrderBy(x => x.Number))
                .ToListAsync();
            return ServiceResult<IReadOnlyList<InspectionPointDto>>.Ok(points);
        }

        public async Task<ServiceResult<InspectionPointDto>> GetAsync(Guid id)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<InspectionPointDto>();
            }

            var dto = await Project(db.InspectionPoints.AsNoTracking()
                    .Where(x => x.Id == id && db.PlanSheets.Any(s => s.Id == x.PlanSheetId
                        && db.Projects.Any(p => p.Id == s.ProjectId && p.CompanyRoleId == companyId.Value))))
                .FirstOrDefaultAsync();
            return dto is null ? ServiceResult.NotFound().As<InspectionPointDto>() : dto;
        }

        private static IQueryable<InspectionPointDto> Project(IQueryable<InspectionPoint> query) =>
            query.Select(x => new InspectionPointDto(
                x.Id, x.PlanSheetId, x.Number, x.X, x.Y, x.ZoneId, x.ZoneCode, x.ZoneName, x.Note,
                x.Defects.Select(d => new PointDefectDto(d.DefectId, d.DefectCode, d.DefectName)).ToList(),
                x.Photos.OrderBy(p => p.SortOrder)
                    .Select(p => new PointPhotoDto(p.Id, p.FileName, p.StoragePath, p.SortOrder, p.CreatedAt))
                    .ToList(),
                RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt));
    }
}
