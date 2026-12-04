using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Controllers
{
    public static class ServiceResultMvcExtensions
    {
        /// <summary>把服務層的驗證錯誤與衝突訊息放進 ModelState，讓頁面以驗證訊息顯示。</summary>
        public static void AddServiceErrors(this ModelStateDictionary modelState, ServiceResult result)
        {
            foreach (var (field, messages) in result.Errors)
            {
                foreach (var message in messages)
                {
                    modelState.AddModelError(field, message);
                }
            }

            if (result.Message is not null)
            {
                modelState.AddModelError(string.Empty, result.Message);
            }
        }
    }
}
