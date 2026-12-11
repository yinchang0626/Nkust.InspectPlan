using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    public class PlanSheetRepository(ApplicationDbContext db) : IPlanSheetRepository
    {
        public Task<PlanSheet?> GetForCompanyAsync(Guid id, string companyRoleId) =>
            db.PlanSheets
                .Where(x => x.Id == id && db.Projects.Any(p => p.Id == x.ProjectId && p.CompanyRoleId == companyRoleId))
                .FirstOrDefaultAsync();

        public Task<bool> ExistsForProjectAsync(Guid projectId) =>
            db.PlanSheets.AnyAsync(x => x.ProjectId == projectId);

        public void Add(PlanSheet sheet) => db.PlanSheets.Add(sheet);

        public void Remove(PlanSheet sheet) => db.PlanSheets.Remove(sheet);

        public void SetExpectedVersion(PlanSheet sheet, byte[] rowVersion) =>
            db.Entry(sheet).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }
}
