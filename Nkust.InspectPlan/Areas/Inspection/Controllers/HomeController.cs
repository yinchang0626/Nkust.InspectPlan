using Microsoft.AspNetCore.Mvc;

namespace Nkust.InspectPlan.Areas.Inspection.Controllers
{
    [Area("Inspection")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
