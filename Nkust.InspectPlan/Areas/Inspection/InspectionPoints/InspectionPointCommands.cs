using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Data;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.InspectionPoints
{
    /// <summary>
    /// 標記點的新增、修改、刪除與照片。只能操作登入者驗屋廠商（經由平面圖、案件）的標記點。
    /// 流程：取聚合 → 透過 IBasicDataLookup 取新選取項目的快照 → 呼叫聚合方法 → 交給 UnitOfWork 儲存。
    /// </summary>
    public class InspectionPointCommands(
        IInspectionPointRepository points,
        IPlanSheetRepository planSheets,
        IBasicDataLookup basicData,
        CurrentCompany company,
        IUnitOfWork unitOfWork)
    {
        public const string ZoneNotFoundMessage = "選取的區域不存在。";
        public const string DefectNotFoundMessage = "選取的缺失定義不存在。";

        /// <summary>兩人同時在同一張圖新增標記點時，配號會衝突；自動重試的次數。</summary>
        private const int NumberAllocationAttempts = 5;

        private sealed record Selection(ZoneSnapshot? Zone, IReadOnlyList<DefectSnapshot> NewDefects);

        public async Task<ServiceResult<InspectionPointDto>> CreateAsync(Guid planSheetId, InspectionPointInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<InspectionPointDto>();
            }

            var selection = await ResolveSelectionAsync(input, currentZoneId: null, input.DefectIds.Distinct().ToList());
            if (!selection.Succeeded)
            {
                return selection.As<InspectionPointDto>();
            }

            for (var attempt = 1; ; attempt++)
            {
                var sheet = await planSheets.GetForCompanyAsync(planSheetId, companyId.Value!);
                if (sheet is null)
                {
                    return ServiceResult.NotFound().As<InspectionPointDto>();
                }

                InspectionPoint point;
                try
                {
                    point = new InspectionPoint(sheet.Id, sheet.AllocatePointNumber(), input.X, input.Y);
                    Apply(point, input, selection.Value!);
                }
                catch (DomainException ex)
                {
                    return ServiceResult.Invalid(ex.Field, ex.Message).As<InspectionPointDto>();
                }

                points.Add(point);
                var saved = await unitOfWork.SaveAsync();
                if (saved.Succeeded)
                {
                    return InspectionPointDto.From(point);
                }

                if (saved.Status != ServiceStatus.Conflict || attempt >= NumberAllocationAttempts)
                {
                    return saved.As<InspectionPointDto>();
                }
            }
        }

        public async Task<ServiceResult<InspectionPointDto>> UpdateAsync(Guid id, InspectionPointInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<InspectionPointDto>();
            }

            var point = await points.GetForCompanyAsync(id, companyId.Value!);
            if (point is null)
            {
                return ServiceResult.NotFound().As<InspectionPointDto>();
            }

            if (!RowVersionText.TryParse(input.RowVersion, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict().As<InspectionPointDto>();
            }

            points.SetExpectedVersion(point, rowVersion);

            var selection = await ResolveSelectionAsync(input, point.ZoneId, point.NewlySelectedDefectIds(input.DefectIds));
            if (!selection.Succeeded)
            {
                return selection.As<InspectionPointDto>();
            }

            try
            {
                point.MoveTo(input.X, input.Y);
                Apply(point, input, selection.Value!);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<InspectionPointDto>();
            }

            points.Update(point);
            var saved = await unitOfWork.SaveAsync();
            return saved.Succeeded ? InspectionPointDto.From(point) : saved.As<InspectionPointDto>();
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? rowVersionText)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId;
            }

            var point = await points.GetForCompanyAsync(id, companyId.Value!);
            if (point is null)
            {
                return ServiceResult.NotFound();
            }

            if (!RowVersionText.TryParse(rowVersionText, out var rowVersion))
            {
                return ServiceResult.ConcurrencyConflict();
            }

            points.SetExpectedVersion(point, rowVersion);
            points.Remove(point);
            return await unitOfWork.SaveAsync();
        }

        public async Task<ServiceResult<PointPhotoDto>> AddPhotoAsync(Guid pointId, PointPhotoInput input)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId.As<PointPhotoDto>();
            }

            var point = await points.GetForCompanyAsync(pointId, companyId.Value!);
            if (point is null)
            {
                return ServiceResult.NotFound().As<PointPhotoDto>();
            }

            PointPhoto photo;
            try
            {
                photo = point.AddPhoto(input.FileName, input.StoragePath);
            }
            catch (DomainException ex)
            {
                return ServiceResult.Invalid(ex.Field, ex.Message).As<PointPhotoDto>();
            }

            var saved = await unitOfWork.SaveAsync();
            return saved.Succeeded ? PointPhotoDto.From(photo) : saved.As<PointPhotoDto>();
        }

        public async Task<ServiceResult> RemovePhotoAsync(Guid pointId, Guid photoId)
        {
            var companyId = await company.GetRoleIdAsync();
            if (!companyId.Succeeded)
            {
                return companyId;
            }

            var point = await points.GetForCompanyAsync(pointId, companyId.Value!);
            if (point is null || !point.HasPhoto(photoId))
            {
                return ServiceResult.NotFound();
            }

            point.RemovePhoto(photoId);
            return await unitOfWork.SaveAsync();
        }

        /// <summary>只對「新選取」的區域與缺失查詢目前名稱作為快照；找不到就回驗證錯誤。</summary>
        private async Task<ServiceResult<Selection>> ResolveSelectionAsync(
            InspectionPointInput input, Guid? currentZoneId, IReadOnlyList<Guid> newDefectIds)
        {
            ZoneSnapshot? zone = null;
            if (input.ZoneId is { } zoneId && zoneId != currentZoneId)
            {
                zone = await basicData.FindZoneAsync(zoneId);
                if (zone is null)
                {
                    return ServiceResult.Invalid(InspectionPoint.ZoneField, ZoneNotFoundMessage).As<Selection>();
                }
            }

            var defects = await basicData.FindDefectsAsync(newDefectIds);
            if (defects.Count != newDefectIds.Count)
            {
                return ServiceResult.Invalid(InspectionPoint.DefectsField, DefectNotFoundMessage).As<Selection>();
            }

            return new Selection(zone, defects);
        }

        private static void Apply(InspectionPoint point, InspectionPointInput input, Selection selection)
        {
            if (input.ZoneId is null)
            {
                point.ClearZone();
            }
            else if (selection.Zone is not null)
            {
                point.ChangeZone(selection.Zone);
            }

            point.ReplaceDefects(input.DefectIds, selection.NewDefects);
            point.SetNote(input.Note);
        }
    }
}
