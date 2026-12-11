using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    public class InspectionPointRepository(ApplicationDbContext db) : IInspectionPointRepository
    {
        public Task<InspectionPoint?> GetForCompanyAsync(Guid id, string companyRoleId) =>
            db.InspectionPoints
                .Where(x => x.Id == id && db.PlanSheets.Any(s => s.Id == x.PlanSheetId
                    && db.Projects.Any(p => p.Id == s.ProjectId && p.CompanyRoleId == companyRoleId)))
                .FirstOrDefaultAsync();

        public Task<bool> ExistsOnSheetAsync(Guid planSheetId) =>
            db.InspectionPoints.AnyAsync(x => x.PlanSheetId == planSheetId);

        public void Add(InspectionPoint point) => db.InspectionPoints.Add(point);

        public void Update(InspectionPoint point) => db.Entry(point).State = EntityState.Modified;

        public void Remove(InspectionPoint point) => db.InspectionPoints.Remove(point);

        public void SetExpectedVersion(InspectionPoint point, byte[] rowVersion) =>
            db.Entry(point).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }
}
