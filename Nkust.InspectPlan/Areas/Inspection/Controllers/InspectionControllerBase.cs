using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.Inspection.Controllers
{
    [Area("Inspection")]
    [Authorize]
    public abstract class InspectionControllerBase : Controller
    {
        /// <summary>
        /// 讀取類失敗的共通處理：NotFound → 404；Forbidden（未對應驗屋廠商）→ 顯示說明頁。
        /// 回傳 null 表示成功，呼叫端繼續。
        /// </summary>
        protected IActionResult? Failure(ServiceResult result) => result.Status switch
        {
            ServiceStatus.Ok => null,
            ServiceStatus.NotFound => NotFound(),
            ServiceStatus.Forbidden => View("NoCompany", result.Message),
            _ => throw new InvalidOperationException($"Unexpected status {result.Status}."),
        };

        /// <summary>寫入類失敗：NotFound／Forbidden 同上；驗證錯誤與衝突放進 ModelState，回傳 null 讓呼叫端重新顯示表單。</summary>
        protected IActionResult? WriteFailure(ServiceResult result)
        {
            if (result.Status is ServiceStatus.Invalid or ServiceStatus.Conflict)
            {
                Nkust.InspectPlan.Controllers.ServiceResultMvcExtensions.AddServiceErrors(ModelState, result);
                return null;
            }

            return Failure(result);
        }
    }
}
