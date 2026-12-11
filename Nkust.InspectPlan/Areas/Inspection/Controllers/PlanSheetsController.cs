using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.Inspection.InspectionPoints;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Areas.Inspection.ViewModels;

namespace Nkust.InspectPlan.Areas.Inspection.Controllers
{
    /// <summary>平面圖管理：/Inspection/PlanSheets。列表在案件明細頁。</summary>
    public class PlanSheetsController(
        ProjectQueries projects,
        PlanSheetQueries sheets,
        PlanSheetCommands commands,
        InspectionPointQueries points) : InspectionControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var sheet = await sheets.GetAsync(id);
            if (Failure(sheet) is { } f1)
            {
                return f1;
            }

            var project = await projects.GetAsync(sheet.Value!.ProjectId);
            var list = await points.ListBySheetAsync(id);
            return Failure(project) ?? Failure(list) ?? View(new PlanSheetDetailsViewModel
            {
                Sheet = sheet.Value!,
                Project = project.Value!,
                Points = list.Value!,
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(Guid projectId)
        {
            var project = await projects.GetAsync(projectId);
            return Failure(project) ?? View(new PlanSheetCreateViewModel { Project = project.Value });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Guid projectId, PlanSheetCreateViewModel form)
        {
            var project = await projects.GetAsync(projectId);
            if (Failure(project) is { } f1)
            {
                return f1;
            }

            form.Project = project.Value;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await commands.CreateAsync(projectId, form);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
            }

            return WriteFailure(result) ?? View(form);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id) => await EditView(id, null);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, PlanSheetEditViewModel form)
        {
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

            return await EditView(id, form);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id) => await EditView(id, null);

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, string? rowVersion)
        {
            var sheet = await sheets.GetAsync(id);
            if (Failure(sheet) is { } f1)
            {
                return f1;
            }

            var result = await commands.DeleteAsync(id, rowVersion);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(ProjectsController.Details), "Projects", new { id = sheet.Value!.ProjectId });
            }

            return WriteFailure(result) ?? await EditView(id, null);
        }

        /// <summary>編輯與刪除確認頁共用：帶入平面圖與所屬案件；form 為 null 時以目前資料填表。</summary>
        private async Task<IActionResult> EditView(Guid id, PlanSheetEditViewModel? form)
        {
            var sheet = await sheets.GetAsync(id);
            if (Failure(sheet) is { } f1)
            {
                return f1;
            }

            var project = await projects.GetAsync(sheet.Value!.ProjectId);
            if (Failure(project) is { } f2)
            {
                return f2;
            }

            form ??= new PlanSheetEditViewModel { Name = sheet.Value.Name, RowVersion = sheet.Value.RowVersion };
            form.Id = id;
            form.Sheet = sheet.Value;
            form.Project = project.Value;
            return View(form);
        }
    }
}
