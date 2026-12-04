using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Nkust.InspectPlan.Controllers;
using Nkust.InspectPlan.Areas.BasicData.Services;
using Nkust.InspectPlan.Areas.BasicData.ViewModels;
using Nkust.InspectPlan.Domain;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    /// <summary>缺失定義與區域共用的 MVC CRUD 頁面；規則在 OptionService。只有 Admin 角色可以使用。</summary>
    [Area("BasicData")]
    [Authorize(Roles = AppRoles.Admin)]
    public abstract class OptionCrudController<TEntity>(OptionService<TEntity> service) : Controller
        where TEntity : OptionAggregateRoot
    {
        /// <summary>共用頁面（Views/Shared）用這個名稱顯示標題，例如「缺失定義」。</summary>
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            ViewData["DisplayName"] = service.DisplayName;
            base.OnActionExecuting(context);
        }

        // GET: /BasicData/{Controller}?search=&page=
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1) =>
            View(new OptionListViewModel
            {
                DisplayName = service.DisplayName,
                Search = search,
                Result = await service.ListAsync(search, page),
            });

        // GET: /BasicData/{Controller}/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(Guid id) => await FormView(id);

        // GET: /BasicData/{Controller}/Create
        [HttpGet]
        public IActionResult Create() => View(new OptionFormViewModel());

        // POST: /BasicData/{Controller}/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(nameof(OptionFormViewModel.Code), nameof(OptionFormViewModel.Name))] OptionFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            return Handle(await service.CreateAsync(form), form);
        }

        // GET: /BasicData/{Controller}/Edit/{id}
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id) => await FormView(id);

        // POST: /BasicData/{Controller}/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, OptionFormViewModel form)
        {
            form.Id = id;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            return Handle(await service.UpdateAsync(id, form), form);
        }

        // GET: /BasicData/{Controller}/Delete/{id}（確認頁）
        [HttpGet]
        public async Task<IActionResult> Delete(Guid id) => await FormView(id);

        // POST: /BasicData/{Controller}/Delete/{id}（軟刪除）
        [HttpPost]
        [ActionName(nameof(Delete))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id, string? rowVersion)
        {
            var result = await service.DeleteAsync(id, rowVersion);
            if (result.Status == ServiceStatus.NotFound)
            {
                return NotFound();
            }

            var current = await service.GetAsync(id);
            var form = current is null ? new OptionFormViewModel { Id = id } : OptionFormViewModel.From(current);
            return Handle(result, form);
        }

        private async Task<IActionResult> FormView(Guid id)
        {
            var dto = await service.GetAsync(id);
            return dto is null ? NotFound() : View(OptionFormViewModel.From(dto));
        }

        /// <summary>成功回列表；失敗把錯誤放進 ModelState 並重新顯示同一頁。</summary>
        private IActionResult Handle(ServiceResult result, OptionFormViewModel form)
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
