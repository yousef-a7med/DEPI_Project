using Hospital.BLL.ModelVM.Appointments;
using Hospital.BLL.Service.Abstraction;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AppointmentController : Controller
    {
        private readonly IAppointmentService appointmentService;
        private readonly IPatientService patientService;
        private readonly IDoctorService doctorService;
        private readonly INurseService nurseService;

        public AppointmentController(
            IAppointmentService appointmentService,
            IPatientService patientService,
            IDoctorService doctorService,
            INurseService nurseService)
        {
            this.appointmentService = appointmentService;
            this.patientService = patientService;
            this.doctorService = doctorService;
            this.nurseService = nurseService;
        }

        private void PopulateDropdowns()
        {
            var patients = patientService.GetAll().Item3 ?? new();
            var doctors = doctorService.GetAll().Item3 ?? new();
            var nurses = nurseService.GetAll().Item3 ?? new();

            ViewBag.Patients = new SelectList(
                patients.Select(p => new { Value = p.Id, Text = string.IsNullOrWhiteSpace(p.UserName) ? p.Email : p.UserName }),
                "Value", "Text");

            ViewBag.Doctors = new SelectList(
                doctors.Select(d => new { Value = d.DoctorId, Text = string.IsNullOrWhiteSpace(d.FullName) ? d.Specialization : d.FullName }),
                "Value", "Text");

            ViewBag.Nurses = new SelectList(
                nurses.Select(n => new { Value = n.NurseId, Text = string.IsNullOrWhiteSpace(n.FullName) ? (n.Department ?? n.NurseId) : n.FullName }),
                "Value", "Text");
        }

        public IActionResult GetAll()
        {
            var result = appointmentService.GetAll();

            if (!result.Item1)
                ViewBag.MessageError = result.Item2;

            return View(result.Item3 ?? new List<GetAllAppointmentVM>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            PopulateDropdowns();
            return View(new CreateAppointmentVM
            {
                AppointmentDate = DateTime.Today,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now.AddHours(1)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveCreate(CreateAppointmentVM appointmentVM)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("Create", appointmentVM);
            }

            var result = appointmentService.Create(appointmentVM);

            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                PopulateDropdowns();
                return View("Create", appointmentVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (id <= 0)
                return RedirectToAction("GetAll");

            var allResult = appointmentService.GetAll();

            var appointment = allResult.Item3?
                .FirstOrDefault(a => a.AppointmentId == id);

            if (appointment is null)
                return RedirectToAction("GetAll");

            var vm = new EditAppointmentVM
            {
                AppointmentId = appointment.AppointmentId,
                AppointmentDate = appointment.AppointmentDate,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                Status = appointment.Status,
                PatientId = appointment.PatientId,
                DoctorId = appointment.DoctorId,
                NurseId = appointment.NurseId,
                Notes = appointment.Notes
            };

            PopulateDropdowns();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEdit(EditAppointmentVM appointmentVM)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("Edit", appointmentVM);
            }

            var result = appointmentService.Edit(appointmentVM);

            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                PopulateDropdowns();
                return View("Edit", appointmentVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string appointmentID)
        {
            var result = appointmentService.Delete(appointmentID);

            if (!result.Item1)
                TempData["MessageError"] = result.Item2;

            return RedirectToAction("GetAll");
        }
    }
}
