using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    /// <summary>案件的讀取：只看得到登入者所屬驗屋廠商的案件，直接投影成 DTO。</summary>
    public class ProjectQueries(ApplicationDbContext db, CurrentCompany company)
    {
        public const int PageSize = 20;

        public async Task<ServiceResult<PagedResult<ProjectDto>>> ListAsync(string? search, int page)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PagedResult<ProjectDto>>();
            }

            page = Math.Max(page, 1);
            var query = db.Projects.AsNoTracking().Where(x => x.CompanyRoleId == companyId.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim();
                query = query.Where(x => x.Code.Contains(keyword) || x.Name.Contains(keyword) || (x.Address != null && x.Address.Contains(keyword)));
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(x => new ProjectDto(
                    x.Id, x.Code, x.Name, x.Address, x.InspectionDate, x.Remark,
                    RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .ToListAsync();

            return new PagedResult<ProjectDto>(items, page, PageSize, total);
        }

        /// <summary>別家廠商的案件一律回 NotFound，不透露是否存在。</summary>
        public async Task<ServiceResult<ProjectDto>> GetAsync(Guid id)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<ProjectDto>();
            }

            var dto = await db.Projects.AsNoTracking()
                .Where(x => x.Id == id && x.CompanyRoleId == companyId.Value)
                .Select(x => new ProjectDto(
                    x.Id, x.Code, x.Name, x.Address, x.InspectionDate, x.Remark,
                    RowVersionText.From(x.RowVersion), x.CreatedAt, x.UpdatedAt))
                .FirstOrDefaultAsync();
            return dto is null ? ServiceResult.NotFound().As<ProjectDto>() : dto;
        }
    }
}
