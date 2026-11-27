using Microsoft.AspNetCore.Mvc;
using Nkust.InspectPlan.Models;
using System.Diagnostics;

namespace Nkust.InspectPlan.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View(new StudentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index([FromForm] StudentViewModel student)
        {
            if (!ModelState.IsValid)
            {
                return View(student);
            }

            ViewData["StudentSubmitted"] = true;
            return View(student);
        }

        public IActionResult Privacy(string id)
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
