using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.PlanSheets
{
    /// <summary>平面圖的新增、改名、刪除。只能操作登入者驗屋廠商案件下的平面圖；仍有標記點的平面圖不能刪除。</summary>
    public class PlanSheetCommands(
        IPlanSheetRepository planSheets,
        IProjectRepository projects,
        IInspectionPointRepository points,
        CurrentCompany company,
        IUnitOfWork unitOfWork)
    {
        public const string HasPointsMessage = "平面圖上還有標記點，請先刪除標記點。";

        public async Task<ServiceResult<PlanSheetDto>> CreateAsync(Guid projectId, PlanSheetCreateInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PlanSheetDto>();
            }

            if (await projects.GetForCompanyAsync(projectId, companyId.Value!) is null)
            {
                return ServiceResult.NotFound().As<PlanSheetDto>();
            }

            PlanSheet sheet;
            try
            {
                sheet = new PlanSheet(projectId, input.Name, input.ImagePath, input.ImageWidth, input.ImageHeight);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<PlanSheetDto>();
            }

            planSheets.Add(sheet);
            var saved = await unitOfWork.SaveAsync();
            return saved.Succeeded ? PlanSheetDto.From(sheet) : saved.As<PlanSheetDto>();
        }

        public async Task<ServiceResult<PlanSheetDto>> UpdateAsync(Guid id, PlanSheetUpdateInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PlanSheetDto>();
            }

            var sheet = await planSheets.GetForCompanyAsync(id, companyId.Value!);
            if (sheet is null)
            {
                return ServiceResult.NotFound().As<PlanSheetDto>();
            }

            if (!RowVersionText.TryParse(input.RowVersion, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict().As<PlanSheetDto>();
            }

            planSheets.SetExpectedVersion(sheet, rowVersion);
            try
            {
                sheet.Rename(input.Name);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<PlanSheetDto>();
            }

            var saved = await unitOfWork.SaveAsync();
            return saved.Succeeded ? PlanSheetDto.From(sheet) : saved.As<PlanSheetDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersionText)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId;
            }

            var sheet = await planSheets.GetForCompanyAsync(id, companyId.Value!);
            if (sheet is null)
            {
                return ServiceResult.NotFound();
            }

            if (await points.ExistsOnSheetAsync(id))
            {
                return ServiceResult.Conflict(HasPointsMessage);
            }

            if (!RowVersionText.TryParse(rowVersionText, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict();
            }

            planSheets.SetExpectedVersion(sheet, rowVersion);
            planSheets.Remove(sheet);
            return await unitOfWork.SaveAsync();
        }
    }
}
