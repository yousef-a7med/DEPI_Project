using Hospital.BLL.ModelVM.MedicalRecords;
using Hospital.BLL.Service.Abstraction;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MedicalRecordController : Controller
    {
        private readonly IMedicalRecordService medicalRecordService;
        private readonly IAppointmentService appointmentService;
        private readonly IDoctorService doctorService;
        private readonly INurseService nurseService;

        public MedicalRecordController(
            IMedicalRecordService medicalRecordService,
            IAppointmentService appointmentService,
            IDoctorService doctorService,
            INurseService nurseService)
        {
            this.medicalRecordService = medicalRecordService;
            this.appointmentService = appointmentService;
            this.doctorService = doctorService;
            this.nurseService = nurseService;
        }

        private void PopulateDropdowns()
        {
            var appointments = appointmentService.GetAll().Item3 ?? new();
            var doctors = doctorService.GetAll().Item3 ?? new();
            var nurses = nurseService.GetAll().Item3 ?? new();

            ViewBag.Appointments = new SelectList(
                appointments.Select(a => new
                {
                    Value = a.AppointmentId,
                    Text = $"#{a.AppointmentId} - {a.PatientName} ({a.AppointmentDate:yyyy-MM-dd})"
                }),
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
            var result = medicalRecordService.GetAll();

            if (!result.Item1)
                ViewBag.MessageError = result.Item2;

            return View(result.Item3 ?? new List<GetAllMedicalRecordVM>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            PopulateDropdowns();
            return View(new CreateMedicalRecordVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveCreate(CreateMedicalRecordVM medicalRecordVM)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("Create", medicalRecordVM);
            }

            var result = medicalRecordService.Create(medicalRecordVM);

            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                PopulateDropdowns();
                return View("Create", medicalRecordVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (id <= 0)
                return RedirectToAction("GetAll");

            var allResult = medicalRecordService.GetAll();

            var record = allResult.Item3?
                .FirstOrDefault(r => r.MedicalRecordId == id);

            if (record is null)
                return RedirectToAction("GetAll");

            var vm = new EditMedicalRecordVM
            {
                MedicalRecordId = record.MedicalRecordId,
                AppointmentId = record.AppointmentId,
                DoctorId = record.DoctorId,
                Diagnosis = record.Diagnosis,
                Symptoms = null,
                TreatmentPlan = null,
                NurseId = null
            };

            PopulateDropdowns();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEdit(EditMedicalRecordVM medicalRecordVM)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("Edit", medicalRecordVM);
            }

            var result = medicalRecordService.Edit(medicalRecordVM);

            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                PopulateDropdowns();
                return View("Edit", medicalRecordVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int recordID)
        {
            var result = medicalRecordService.Delete(recordID);

            if (!result.Item1)
                TempData["MessageError"] = result.Item2;

            return RedirectToAction("GetAll");
        }
    }
}
