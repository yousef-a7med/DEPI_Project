using System.Globalization;

namespace Hospital.PL.Controllers
{
    public class DashBoardController : Controller
    {
        private readonly IPatientService _patientService;

        public DashBoardController(IPatientService patientService)
        {
            _patientService = patientService;
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "Dashboard";
            ViewData["Page"] = "dashboard";
            return View("DashBoard");
        }

        [HttpGet("/dashboard/stats")]
        public IActionResult GetStats()
        {
            var patientsResult = _patientService.GetAll();
            var totalPatients = patientsResult.Item3?.Count ?? 0;

            return Json(new
            {
                totalPatients = totalPatients,
                todaysAppointments = 0,
                activeDoctors = 0,
                revenueThisMonth = 0
            });
        }

        [HttpGet("/dashboard/patients-by-day")]
        public IActionResult GetPatientsByDay()
        {
            var patients = _patientService.GetAll().Item3 ?? new();
            var today = DateTime.Today;

            var days = Enumerable.Range(-6, 7).Select(offset =>
            {
                var date = today.AddDays(offset);
                var count = patients.Count(p => p.CreatedOn.Date == date);

                return new
                {
                    label = date.ToString("ddd", CultureInfo.InvariantCulture),
                    value = count
                };
            }).ToList();

            return Json(days);
        }

        [HttpGet("/dashboard/activity")]
        public IActionResult GetActivity()
        {
            var patients = _patientService.GetAll().Item3 ?? new();

            var activities = patients
                .TakeLast(5)
                .Reverse()
                .Select(p => new
                {
                    message = $"Patient {p.UserName} registered",
                    time = DateTime.Now
                })
                .ToList();

            return Json(activities);
        }
    }
}