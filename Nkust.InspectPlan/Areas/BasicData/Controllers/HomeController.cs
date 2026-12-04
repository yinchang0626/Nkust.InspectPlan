using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Services;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    [Area("BasicData")]
    [Authorize(Roles = AppRoles.Admin)]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
