using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Defects
{
    /// <summary>
    /// 缺失定義的新增、修改、刪除。MVC 與 API Controller 都經由這裡：
    /// 代碼不得重複（含已軟刪除資料）、刪除為軟刪除、以 RowVersion 偵測並行衝突。
    /// </summary>
    public class DefectCommands(IDefectRepository defects, IUnitOfWork unitOfWork)
    {
        public static string DuplicateCodeMessage(string code) => $"缺失定義代碼「{code}」已存在。";

        public async Task<ServiceResult<DefectDto>> CreateAsync(DefectInput input)
        {
            if (await defects.CodeExistsAsync(input.Code, exceptId: null))
            {
                return DuplicateCode(input.Code).As<DefectDto>();
            }

            Defect defect;
            try
            {
                defect = new Defect(input.Code, input.Name);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<DefectDto>();
            }

            defects.Add(defect);
            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? DefectDto.From(defect) : saved.As<DefectDto>();
        }

        public async Task<ServiceResult<DefectDto>> UpdateAsync(Guid id, DefectInput input)
        {
            var defect = await defects.GetAsync(id);
            if (defect is null)
            {
                return ServiceResult.NotFound().As<DefectDto>();
            }

            if (await defects.CodeExistsAsync(input.Code, exceptId: id))
            {
                return DuplicateCode(input.Code).As<DefectDto>();
            }

            if (!RowVersionText.TryParse(input.RowVersion, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict().As<DefectDto>();
            }

            defects.SetExpectedVersion(defect, rowVersion);
            try
            {
                defect.Update(input.Code, input.Name);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<DefectDto>();
            }

            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? DefectDto.From(defect) : saved.As<DefectDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersionText)
        {
            var defect = await defects.GetAsync(id);
            if (defect is null)
            {
                return ServiceResult.NotFound();
            }

            if (!RowVersionText.TryParse(rowVersionText, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict();
            }

            defects.SetExpectedVersion(defect, rowVersion);
            defects.Remove(defect);
            return await unitOfWork.SaveAsync();
        }

        private static ServiceResult DuplicateCode(string code) =>
            ServiceResult.Invalid(nameof(DefectInput.Code), DuplicateCodeMessage(code));
    }
}
