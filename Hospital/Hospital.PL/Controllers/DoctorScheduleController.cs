using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class DoctorScheduleController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
