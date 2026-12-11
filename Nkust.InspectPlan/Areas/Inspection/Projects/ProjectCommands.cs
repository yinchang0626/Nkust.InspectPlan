using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Projects
{
    /// <summary>
    /// 案件的新增、修改、刪除。只能操作登入者所屬驗屋廠商的案件。
    /// 案件編號在同一廠商內不得重複（含已軟刪除案件）；仍有平面圖的案件不能刪除。
    /// </summary>
    public class ProjectCommands(
        IProjectRepository projects,
        IPlanSheetRepository planSheets,
        CurrentCompany company,
        IUnitOfWork unitOfWork)
    {
        public const string HasPlanSheetsMessage = "案件底下還有平面圖，請先刪除平面圖。";

        public static string DuplicateCodeMessage(string code) => $"案件編號「{code}」已存在。";

        public async Task<ServiceResult<ProjectDto>> CreateAsync(ProjectInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<ProjectDto>();
            }

            if (await projects.CodeExistsAsync(companyId.Value!, input.Code, exceptId: null))
            {
                return DuplicateCode(input.Code).As<ProjectDto>();
            }

            Project project;
            try
            {
                project = new Project(companyId.Value!, input.Code, input.Name, input.Address, input.InspectionDate, input.Remark);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<ProjectDto>();
            }

            projects.Add(project);
            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? ProjectDto.From(project) : saved.As<ProjectDto>();
        }

        public async Task<ServiceResult<ProjectDto>> UpdateAsync(Guid id, ProjectInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<ProjectDto>();
            }

            var project = await projects.GetForCompanyAsync(id, companyId.Value!);
            if (project is null)
            {
                return ServiceResult.NotFound().As<ProjectDto>();
            }

            if (await projects.CodeExistsAsync(project.CompanyRoleId, input.Code, exceptId: id))
            {
                return DuplicateCode(input.Code).As<ProjectDto>();
            }

            if (!RowVersionText.TryParse(input.RowVersion, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict().As<ProjectDto>();
            }

            projects.SetExpectedVersion(project, rowVersion);
            try
            {
                project.Update(input.Code, input.Name, input.Address, input.InspectionDate, input.Remark);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<ProjectDto>();
            }

            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? ProjectDto.From(project) : saved.As<ProjectDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersionText)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId;
            }

            var project = await projects.GetForCompanyAsync(id, companyId.Value!);
            if (project is null)
            {
                return ServiceResult.NotFound();
            }

            if (await planSheets.ExistsForProjectAsync(id))
            {
                return ServiceResult.Conflict(HasPlanSheetsMessage);
            }

            if (!RowVersionText.TryParse(rowVersionText, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict();
            }

            projects.SetExpectedVersion(project, rowVersion);
            projects.Remove(project);
            return await unitOfWork.SaveAsync();
        }

        private static ServiceResult DuplicateCode(string code) =>
            ServiceResult.Invalid(nameof(ProjectInput.Code), DuplicateCodeMessage(code));
    }
}
