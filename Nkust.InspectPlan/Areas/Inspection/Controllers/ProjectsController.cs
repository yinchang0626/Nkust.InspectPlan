using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.Inspection.PlanSheets;
using Nkust.InspectPlan.Areas.Inspection.Projects;
using Nkust.InspectPlan.Areas.Inspection.ViewModels;

namespace Nkust.InspectPlan.Areas.Inspection.Controllers
{
    /// <summary>案件管理：/Inspection/Projects</summary>
    public class ProjectsController(ProjectQueries projects, ProjectCommands commands, PlanSheetQueries sheets) : InspectionControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var result = await projects.ListAsync(search, page);
            return Failure(result) ?? View(new ProjectListViewModel { Search = search, Result = result.Value! });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var project = await projects.GetAsync(id);
            if (Failure(project) is { } failure)
            {
                return failure;
            }

            var list = await sheets.ListByProjectAsync(id);
            return Failure(list) ?? View(new ProjectDetailsViewModel { Project = project.Value!, PlanSheets = list.Value! });
        }

        [HttpGet]
        public IActionResult Create() => View(new ProjectFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await commands.CreateAsync(form);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
            }

            return WriteFailure(result) ?? View(form);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var project = await projects.GetAsync(id);
            return Failure(project) ?? View(ProjectFormViewModel.From(project.Value!));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, ProjectFormViewModel form)
        {
            form.Id = id;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await commands.UpdateAsync(id, form);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            return WriteFailure(result) ?? View(form);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id)
        {
            var project = await projects.GetAsync(id);
            return Failure(project) ?? View(ProjectFormViewModel.From(project.Value!));
        }

        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, string? rowVersion)
        {
            var result = await commands.DeleteAsync(id, rowVersion);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }

            if (WriteFailure(result) is { } failure)
            {
                return failure;
            }

            var project = await projects.GetAsync(id);
            return Failure(project) ?? View(ProjectFormViewModel.From(project.Value!));
        }
    }
}
