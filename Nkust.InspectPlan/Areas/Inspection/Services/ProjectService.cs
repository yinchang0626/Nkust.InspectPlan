using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nkust.InspectPlan.Areas.Inspection.Models;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Services
{
    public record ProjectDto(
        Guid Id, string Code, string Name, string? Address, DateOnly? InspectionDate, string? Remark,
        string? RowVersion, DateTime CreatedAt, DateTime? UpdatedAt);

    public class ProjectInput
    {
        [Display(Name = "案件編號")]
        [Required(ErrorMessage = "請輸入案件編號。")]
        [StringLength(Project.CodeMaxLength, ErrorMessage = "案件編號不可超過 {1} 個字。")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "案件名稱")]
        [Required(ErrorMessage = "請輸入案件名稱。")]
        [StringLength(Project.NameMaxLength, ErrorMessage = "案件名稱不可超過 {1} 個字。")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "驗屋地址")]
        [StringLength(Project.AddressMaxLength, ErrorMessage = "驗屋地址不可超過 {1} 個字。")]
        public string? Address { get; set; }

        [Display(Name = "預定驗屋日期")]
        public DateOnly? InspectionDate { get; set; }

        [Display(Name = "備註")]
        [StringLength(Project.RemarkMaxLength, ErrorMessage = "備註不可超過 {1} 個字。")]
        public string? Remark { get; set; }

        /// <summary>並行版本（Base64）。修改時必填，新增時忽略。</summary>
        public string? RowVersion { get; set; }
    }

    /// <summary>
    /// 案件 CRUD。只能看到與操作登入者所屬驗屋廠商的案件。
    /// 案件編號在同一廠商內不得重複（含已軟刪除案件）；仍有平面圖的案件不能刪除。
    /// </summary>
    public class ProjectService(ApplicationDbContext db, CurrentCompany company)
    {
        public const int PageSize = 20;
        public const string HasPlanSheetsMessage = "案件底下還有平面圖，請先刪除平面圖。";

        public static string DuplicateCodeMessage(string code) => $"案件編號「{code}」已存在。";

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
                .ToListAsync();

            return new PagedResult<ProjectDto>(items.Select(ToDto).ToList(), page, PageSize, total);
        }

        public async Task<ServiceResult<ProjectDto>> GetAsync(Guid id)
        {
            var found = await FindAsync(id, tracking: false);
            return found.Succeeded ? ToDto(found.Value!) : found.As<ProjectDto>();
        }

        public async Task<ServiceResult<ProjectDto>> CreateAsync(ProjectInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<ProjectDto>();
            }

            if (await CodeExistsAsync(companyId.Value!, input.Code, exceptId: null))
            {
                return DuplicateCode(input.Code).As<ProjectDto>();
            }

            var project = new Project(companyId.Value!, input.Code, input.Name);
            project.Update(input.Code, input.Name, input.Address, input.InspectionDate, input.Remark);
            db.Projects.Add(project);
            var saved = await Persistence.SaveAsync(db, () => DuplicateCode(input.Code));
            return saved.Succeeded ? ToDto(project) : saved.As<ProjectDto>();
        }

        public async Task<ServiceResult<ProjectDto>> UpdateAsync(Guid id, ProjectInput input)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found.As<ProjectDto>();
            }

            var project = found.Value!;
            if (await CodeExistsAsync(project.CompanyRoleId, input.Code, exceptId: id))
            {
                return DuplicateCode(input.Code).As<ProjectDto>();
            }

            if (!Persistence.TryApplyRowVersion(db, project, input.RowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage).As<ProjectDto>();
            }

            project.Update(input.Code, input.Name, input.Address, input.InspectionDate, input.Remark);
            var saved = await Persistence.SaveAsync(db, () => DuplicateCode(input.Code));
            return saved.Succeeded ? ToDto(project) : saved.As<ProjectDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersion)
        {
            var found = await FindAsync(id, tracking: true);
            if (!found.Succeeded)
            {
                return found;
            }

            if (await db.PlanSheets.AnyAsync(x => x.ProjectId == id))
            {
                return ServiceResult.Conflict(HasPlanSheetsMessage);
            }

            if (!Persistence.TryApplyRowVersion(db, found.Value!, rowVersion))
            {
                return ServiceResult.Conflict(Persistence.ConcurrencyMessage);
            }

            db.Projects.Remove(found.Value!);
            return await Persistence.SaveAsync(db);
        }

        /// <summary>找出屬於登入者驗屋廠商的案件；別家廠商的案件一律回 NotFound，不透露是否存在。</summary>
        internal async Task<ServiceResult<Project>> FindAsync(Guid id, bool tracking)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<Project>();
            }

            var query = tracking ? db.Projects : db.Projects.AsNoTracking();
            var project = await query.FirstOrDefaultAsync(x => x.Id == id && x.CompanyRoleId == companyId.Value);
            return project is null ? ServiceResult.NotFound().As<Project>() : project;
        }

        private static ServiceResult DuplicateCode(string code) => ServiceResult.Invalid(nameof(ProjectInput.Code), DuplicateCodeMessage(code));

        private Task<bool> CodeExistsAsync(string companyRoleId, string code, Guid? exceptId) =>
            db.Projects.IgnoreQueryFilters().AnyAsync(x => x.CompanyRoleId == companyRoleId && x.Code == code && x.Id != exceptId);

        private static ProjectDto ToDto(Project x) => new(
            x.Id, x.Code, x.Name, x.Address, x.InspectionDate, x.Remark,
            Persistence.ToRowVersionString(x.RowVersion), x.CreatedAt, x.UpdatedAt);
    }
}
