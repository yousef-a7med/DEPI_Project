using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashBoardController : Controller
    {
        private const int LowStockThreshold = 50;
        private readonly IMedicationService _medicationService;
        private readonly IPrescriptionItemService _prescriptionItemService;
        private readonly IPatientService _patientService;
        private readonly IDoctorService _doctorService;
        private readonly IPrescriptionService _prescriptionService;
        private readonly INurseService _nurseService;
        private readonly UserManager<User> _userManager;
        private readonly IAppointmentService _appointmentService;
        private readonly IMedicalRecordService _medicalRecordService;

        public DashBoardController(
            IPatientService patientService,
            IDoctorService doctorService,
            IPrescriptionService prescriptionService,
            IMedicationService medicationService,
            IPrescriptionItemService prescriptionItemService,
            INurseService nurseService,
            UserManager<User> userManager,
            IAppointmentService appointmentService,
            IMedicalRecordService medicalRecordService)
        {
            _medicationService = medicationService;
            _prescriptionItemService = prescriptionItemService;
            _patientService = patientService;
            _doctorService = doctorService;
            _prescriptionService = prescriptionService;
            _nurseService = nurseService;
            _userManager = userManager;
            _appointmentService = appointmentService;
            _medicalRecordService = medicalRecordService;
        }

        private async Task SetUserViewData()
        {
            var user = await _userManager.GetUserAsync(User);
            var fullName = !string.IsNullOrWhiteSpace(user?.FullName)
                ? user.FullName
                : (user?.UserName ?? User.Identity?.Name ?? "Admin");

            var roles = user != null ? await _userManager.GetRolesAsync(user) : Array.Empty<string>();
            var role = roles.FirstOrDefault() ?? user?.Role.ToString() ?? "Admin";

            var initials = string.Concat(
                fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Take(2)
                        .Select(s => char.ToUpperInvariant(s[0]))
            );

            ViewData["FullName"] = fullName;
            ViewData["UserName"] = fullName;
            ViewData["UserRole"] = role;
            ViewData["UserInitials"] = string.IsNullOrEmpty(initials) ? "A" : initials;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Dashboard";
            ViewData["Page"] = "dashboard";
            await SetUserViewData();
            return View("DashBoard");
        }

        [HttpGet("/dashboard/stats")]
        public IActionResult GetStats()
        {
            var medications = _medicationService.GetAll().Item3 ?? new();
            var prescriptionItems = _prescriptionItemService.GetAll().Item3 ?? new();
            var today = DateTime.Today;

            var totalPatients = _patientService.GetAll().Item3?.Count ?? 0;
            var totalDoctors = _doctorService.GetAll().Item3?.Count ?? 0;
            var totalNurses = _nurseService.GetAll().Item3?.Count ?? 0;
            var totalAppointments = _appointmentService.GetAll().Item3?.Count ?? 0;
            var totalPrescriptions = _prescriptionService.GetAll().Item3?.Count ?? 0;
            var totalMedicalRecords = _medicalRecordService.GetAll().Item3?.Count ?? 0;

            return Json(new
            {
                totalPatients,
                totalAppointments,
                todaysAppointments = totalAppointments,
                totalDoctors,
                activeDoctors = totalDoctors,
                totalNurses,
                totalPrescriptions,
                totalMedicalRecords,
                revenueThisMonth = 0,
                totalMedications = medications.Count,
                lowStockMedications = medications.Count(m => m.StockQuantity <= LowStockThreshold),
                expiredMedications = medications.Count(m => m.ExpiryDate.HasValue && m.ExpiryDate.Value.Date <= today),
                totalPrescriptionItems = prescriptionItems.Count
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
                .OrderByDescending(p => p.CreatedOn)
                .Take(5)
                .Select(p => new
                {
                    message = $"Patient {p.UserName} registered",
                    time = p.CreatedOn
                })
                .ToList();

            return Json(activities);
        }
    }
}
