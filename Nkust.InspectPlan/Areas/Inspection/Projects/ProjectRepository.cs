using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;

namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    public class ProjectRepository(ApplicationDbContext db) : IProjectRepository
    {
        public Task<Project?> GetForCompanyAsync(Guid id, string companyRoleId) =>
            db.Projects.FirstOrDefaultAsync(x => x.Id == id && x.CompanyRoleId == companyRoleId);

        public Task<bool> CodeExistsAsync(string companyRoleId, string code, Guid? exceptId) =>
            db.Projects.IgnoreQueryFilters().AnyAsync(x => x.CompanyRoleId == companyRoleId && x.Code == code && x.Id != exceptId);

        public void Add(Project project) => db.Projects.Add(project);

        public void Remove(Project project) => db.Projects.Remove(project);

        public void SetExpectedVersion(Project project, byte[] rowVersion) =>
            db.Entry(project).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }
}
