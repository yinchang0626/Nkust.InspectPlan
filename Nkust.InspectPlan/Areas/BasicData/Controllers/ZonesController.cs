using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Areas.BasicData.Zones;
using Nkust.InspectPlan.Areas.BasicData.ViewModels;
using Nkust.InspectPlan.Controllers;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    /// <summary>區域維護：/BasicData/Zones。只有 Admin 角色可以使用。</summary>
    [Area("BasicData")]
    [Authorize(Roles = AppRoles.Admin)]
    public class ZonesController(ZoneQueries queries, ZoneCommands commands) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1) =>
            View(new ZoneListViewModel { Search = search, Result = await queries.ListAsync(search, page) });

        [HttpGet]
        public async Task<IActionResult> Details(Guid id) => await FormView(id);

        [HttpGet]
        public IActionResult Create() => View(new ZoneFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(nameof(ZoneFormViewModel.Code), nameof(ZoneFormViewModel.Name))] ZoneFormViewModel form)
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
        public async Task<IActionResult> Edit(Guid id, ZoneFormViewModel form)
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
            var form = current is null ? new ZoneFormViewModel { Id = id } : ZoneFormViewModel.From(current);
            return Handle(result, form);
        }

        private async Task<IActionResult> FormView(Guid id)
        {
            var dto = await queries.GetAsync(id);
            return dto is null ? NotFound() : View(ZoneFormViewModel.From(dto));
        }

        /// <summary>成功回列表；失敗把錯誤放進 ModelState 並重新顯示同一頁。</summary>
        private IActionResult Handle(ServiceResult result, ZoneFormViewModel form)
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
