using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class DoctorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
