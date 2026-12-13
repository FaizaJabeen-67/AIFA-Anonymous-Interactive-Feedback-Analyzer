using Microsoft.AspNetCore.Mvc;

namespace AIFA.Controllers
{
    public class LandingController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
