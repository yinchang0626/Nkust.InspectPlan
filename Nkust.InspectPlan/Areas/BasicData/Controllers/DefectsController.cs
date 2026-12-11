using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.BasicData.Defects;
using Nkust.InspectPlan.Areas.BasicData.ViewModels;
using Nkust.InspectPlan.Controllers;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    /// <summary>缺失定義維護：/BasicData/Defects。只有 Admin 角色可以使用。</summary>
    [Area("BasicData")]
    [Authorize(Roles = AppRoles.Admin)]
    public class DefectsController(DefectQueries queries, DefectCommands commands) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1) =>
            View(new DefectListViewModel { Search = search, Result = await queries.ListAsync(search, page) });

        [HttpGet]
        public async Task<IActionResult> Details(Guid id) => await FormView(id);

        [HttpGet]
        public IActionResult Create() => View(new DefectFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(nameof(DefectFormViewModel.Code), nameof(DefectFormViewModel.Name))] DefectFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            return Handle(await commands.CreateAsync(form), form);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id) => await FormView(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, DefectFormViewModel form)
        {
            form.Id = id;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            return Handle(await commands.UpdateAsync(id, form), form);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(Guid id) => await FormView(id);

        /// <summary>軟刪除。</summary>
        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, string? rowVersion)
        {
            var result = await commands.DeleteAsync(id, rowVersion);
            if (result.Status == ServiceStatus.NotFound)
            {
                return NotFound();
            }

            var current = await queries.GetAsync(id);
            var form = current is null ? new DefectFormViewModel { Id = id } : DefectFormViewModel.From(current);
            return Handle(result, form);
        }

        private async Task<IActionResult> FormView(Guid id)
        {
            var dto = await queries.GetAsync(id);
            return dto is null ? NotFound() : View(DefectFormViewModel.From(dto));
        }

        /// <summary>成功回列表；失敗把錯誤放進 ModelState 並重新顯示同一頁。</summary>
        private IActionResult Handle(ServiceResult result, DefectFormViewModel form)
        {
            switch (result.Status)
            {
                case ServiceStatus.Ok:
                    return RedirectToAction(nameof(Index));
                case ServiceStatus.NotFound:
                    return NotFound();
            }

            ModelState.AddServiceErrors(result);
            return View(form);
        }
    }
}
