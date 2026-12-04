using Microsoft.AspNetCore.Mvc;

namespace Nkust.InspectPlan.Areas.BasicData.Controllers
{
    [Area("BasicData")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
