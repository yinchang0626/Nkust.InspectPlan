using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Areas.Inspection.ViewModels;

namespace Nkust.InspectPlan.Areas.Inspection.Controllers
{
    /// <summary>標記點管理：/Inspection/Points。列表在平面圖明細頁。</summary>
    public class PointsController(
        ProjectQueries projects,
        PlanSheetQueries sheets,
        InspectionPointQueries points,
        InspectionPointCommands commands,
        ZoneQueries zones,
        DefectQueries defects) : InspectionControllerBase
    {
        [HttpGet]
        public Task<IActionResult> Details(Guid id) => DetailsView(id, "Details");

        /// <summary>明細、刪除確認與照片表單錯誤共用同一份資料。</summary>
        private async Task<IActionResult> DetailsView(Guid id, string viewName)
        {
            var point = await points.GetAsync(id);
            if (Failure(point) is { } f1)
            {
                return f1;
            }

            var sheet = await sheets.GetAsync(point.Value!.PlanSheetId);
            if (Failure(sheet) is { } f2)
            {
                return f2;
            }

            var project = await projects.GetAsync(sheet.Value!.ProjectId);
            return Failure(project) ?? View(viewName, new PointDetailsViewModel
            {
                Point = point.Value,
                Sheet = sheet.Value,
                Project = project.Value!,
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(Guid planSheetId) =>
            await FormView(planSheetId, new PointFormViewModel { X = 0.5, Y = 0.5 });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Guid planSheetId, PointFormViewModel form)
        {
            if (ModelState.IsValid)
            {
                var result = await commands.CreateAsync(planSheetId, form);
                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
                }

                if (WriteFailure(result) is { } failure)
                {
                    return failure;
                }
            }

            return await FormView(planSheetId, form);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var point = await points.GetAsync(id);
            return Failure(point) ?? await FormView(point.Value!.PlanSheetId, PointFormViewModel.From(point.Value));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, PointFormViewModel form)
        {
            var current = await points.GetAsync(id);
            if (Failure(current) is { } f1)
            {
                return f1;
            }

            form.Id = id;
            form.Number = current.Value!.Number;
            form.SnapshotDefects = current.Value.Defects;
            if (ModelState.IsValid)
            {
                var result = await commands.UpdateAsync(id, form);
                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Details), new { id });
                }

                if (WriteFailure(result) is { } failure)
                {
                    return failure;
                }
            }

            return await FormView(current.Value.PlanSheetId, form);
        }

        [HttpGet]
        public Task<IActionResult> Delete(Guid id) => DetailsView(id, "Delete");

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, string? rowVersion)
        {
            var point = await points.GetAsync(id);
            if (Failure(point) is { } f1)
            {
                return f1;
            }

            var result = await commands.DeleteAsync(id, rowVersion);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(PlanSheetsController.Details), "PlanSheets", new { id = point.Value!.PlanSheetId });
            }

            return WriteFailure(result) ?? await DetailsView(id, "Delete");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPhoto(Guid id, [Bind(Prefix = nameof(PointDetailsViewModel.NewPhoto))] PointPhotoInput input)
        {
            if (ModelState.IsValid)
            {
                var result = await commands.AddPhotoAsync(id, input);
                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Details), new { id });
                }

                if (WriteFailure(result) is { } failure)
                {
                    return failure;
                }
            }

            return await DetailsView(id, "Details");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePhoto(Guid id, Guid photoId)
        {
            var result = await commands.RemovePhotoAsync(id, photoId);
            return Failure(result) ?? RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>新增與編輯共用：帶入平面圖、案件與區域／缺失選項。</summary>
        private async Task<IActionResult> FormView(Guid planSheetId, PointFormViewModel form)
        {
            var sheet = await sheets.GetAsync(planSheetId);
            if (Failure(sheet) is { } f1)
            {
                return f1;
            }

            var project = await projects.GetAsync(sheet.Value!.ProjectId);
            if (Failure(project) is { } f2)
            {
                return f2;
            }

            form.Sheet = sheet.Value;
            form.Project = project.Value;
            form.ZoneOptions = (await zones.AllAsync())
                .Select(z => new SelectListItem($"{z.Name}（{z.Code}）", z.Id.ToString(), z.Id == form.ZoneId));
            form.DefectOptions = (await defects.AllAsync())
                .Select(d => new SelectListItem($"{d.Name}（{d.Code}）", d.Id.ToString(), form.DefectIds.Contains(d.Id)));
            return View(form);
        }
    }
}
