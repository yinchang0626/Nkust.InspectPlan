using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Zones
{
    /// <summary>
    /// 區域的新增、修改、刪除。MVC 與 API Controller 都經由這裡：
    /// 代碼不得重複（含已軟刪除資料）、刪除為軟刪除、以 RowVersion 偵測並行衝突。
    /// </summary>
    public class ZoneCommands(IZoneRepository zones, IUnitOfWork unitOfWork)
    {
        public static string DuplicateCodeMessage(string code) => $"區域代碼「{code}」已存在。";

        public async Task<ServiceResult<ZoneDto>> CreateAsync(ZoneInput input)
        {
            if (await zones.CodeExistsAsync(input.Code, exceptId: null))
            {
                return DuplicateCode(input.Code).As<ZoneDto>();
            }

            Zone zone;
            try
            {
                zone = new Zone(input.Code, input.Name);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<ZoneDto>();
            }

            zones.Add(zone);
            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? ZoneDto.From(zone) : saved.As<ZoneDto>();
        }

        public async Task<ServiceResult<ZoneDto>> UpdateAsync(Guid id, ZoneInput input)
        {
            var zone = await zones.GetAsync(id);
            if (zone is null)
            {
                return ServiceResult.NotFound().As<ZoneDto>();
            }

            if (await zones.CodeExistsAsync(input.Code, exceptId: id))
            {
                return DuplicateCode(input.Code).As<ZoneDto>();
            }

            if (!RowVersionText.TryParse(input.RowVersion, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict().As<ZoneDto>();
            }

            zones.SetExpectedVersion(zone, rowVersion);
            try
            {
                zone.Update(input.Code, input.Name);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<ZoneDto>();
            }

            var saved = await unitOfWork.SaveAsync(() => DuplicateCode(input.Code));
            return saved.Succeeded ? ZoneDto.From(zone) : saved.As<ZoneDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersionText)
        {
            var zone = await zones.GetAsync(id);
            if (zone is null)
            {
                return ServiceResult.NotFound();
            }

            if (!RowVersionText.TryParse(rowVersionText, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict();
            }

            zones.SetExpectedVersion(zone, rowVersion);
            zones.Remove(zone);
            return await unitOfWork.SaveAsync();
        }

        private static ServiceResult DuplicateCode(string code) =>
            ServiceResult.Invalid(nameof(ZoneInput.Code), DuplicateCodeMessage(code));
    }
}
