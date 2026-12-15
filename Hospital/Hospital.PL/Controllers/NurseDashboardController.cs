using Hospital.BLL.ModelVM.NursePortalVM;
using Hospital.DAL.DataBase;
using Hospital.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Nurse")]
    public class NurseDashboardController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly HospitalDbContext _context;

        public NurseDashboardController(UserManager<User> userManager, HospitalDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        private async Task<Nurse?> GetCurrentNurseAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return null;

            var nurse = await _context.Nurses
                .Include(n => n.User)
                .FirstOrDefaultAsync(n => n.UserID == userId && !n.IsDeleted);

            if (nurse is null)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    nurse = new Nurse
                    {
                        NurseId = Guid.NewGuid().ToString(),
                        UserID = user.Id,
                        Department = "General",
                        Shift = "Morning (8 AM - 4 PM)",
                        LicenseNumber = "-"
                    };
                    _context.Nurses.Add(nurse);
                    await _context.SaveChangesAsync();
                    nurse.User = user;
                }
            }

            return nurse;
        }

        public async Task<IActionResult> Index()
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var todayAppts = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Where(a => !a.IsDeleted
                         && a.AppointmentDate >= today
                         && a.AppointmentDate < tomorrow
                         && (a.NurseId == nurse.NurseId || a.NurseId == null))
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            var upcomingAppts = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Where(a => !a.IsDeleted
                         && a.AppointmentDate >= tomorrow
                         && a.NurseId == nurse.NurseId)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Take(5)
                .ToListAsync();

            var prescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.PrescriptionItems)
                .Where(p => !p.IsDeleted)
                .OrderByDescending(p => p.IssuedDate)
                .Take(15)
                .ToListAsync();

            var records = await _context.MedicalRecords
                .Include(r => r.Appointment).ThenInclude(a => a!.Patient)
                .Where(r => !r.IsDeleted && r.NurseId == nurse.NurseId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .ToListAsync();

            NurseAppointmentRow ToApptRow(Appointment a) => new()
            {
                AppointmentId = a.AppointmentId,
                PatientName = a.Patient?.UserName ?? "Patient",
                DoctorName = a.Doctor?.User?.FullName ?? a.Doctor?.User?.UserName ?? "Doctor",
                Date = a.AppointmentDate.ToString("yyyy-MM-dd"),
                Time = a.StartTime.ToString("hh:mm tt"),
                Status = a.Status,
                IsAssignedToMe = a.NurseId == nurse.NurseId
            };

            var vm = new NursePortalVM
            {
                NurseId = nurse.NurseId,
                NurseName = nurse.User?.FullName ?? nurse.User?.UserName ?? "Nurse",
                Email = nurse.User?.Email ?? "",
                Department = string.IsNullOrWhiteSpace(nurse.Department) ? "General" : nurse.Department,
                Shift = string.IsNullOrWhiteSpace(nurse.Shift) ? "Not Assigned" : nurse.Shift,
                LicenseNumber = string.IsNullOrWhiteSpace(nurse.LicenseNumber) ? "-" : nurse.LicenseNumber,

                TodayAppointmentsCount = todayAppts.Count,
                PendingPrescriptionsCount = await _context.Prescriptions.CountAsync(p => !p.IsDeleted && p.Status == "Pending"),
                TotalPrescriptionsCount = await _context.Prescriptions.CountAsync(p => !p.IsDeleted),
                MedicalRecordsCount = await _context.MedicalRecords.CountAsync(r => !r.IsDeleted && r.NurseId == nurse.NurseId),

                TodayAppointments = todayAppts.Select(ToApptRow).ToList(),
                UpcomingAppointments = upcomingAppts.Select(ToApptRow).ToList(),
                Prescriptions = prescriptions.Select(p => new NursePrescriptionRow
                {
                    PrescriptionId = p.PrescriptionId,
                    PatientName = p.Patient?.UserName ?? "Patient",
                    IssuedDate = p.IssuedDate.ToString("yyyy-MM-dd"),
                    Status = p.Status ?? "Pending",
                    Instructions = string.IsNullOrWhiteSpace(p.Instructions) ? "-" : p.Instructions,
                    ItemsCount = p.PrescriptionItems?.Count ?? 0
                }).ToList(),
                MedicalRecords = records.Select(r => new NurseMedicalRecordRow
                {
                    MedicalRecordId = r.MedicalRecordId,
                    PatientName = r.Appointment?.Patient?.UserName ?? "Patient",
                    Diagnosis = r.Diagnosis ?? "-",
                    TreatmentPlan = r.TreatmentPlan ?? "-",
                    CreatedAt = r.CreatedAt.ToString("yyyy-MM-dd")
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateShift(string shift, string department)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            if (!string.IsNullOrWhiteSpace(shift))
                nurse.Shift = shift.Trim();

            if (!string.IsNullOrWhiteSpace(department))
                nurse.Department = department.Trim();

            nurse.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Shift & Department updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssistAppointment(int id)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var appt = await _context.Appointments.FirstOrDefaultAsync(a => a.AppointmentId == id && !a.IsDeleted);
            if (appt is null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            appt.NurseId = nurse.NurseId;
            appt.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "You are now assigned to assist this appointment.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DispensePrescription(int id)
        {
            var prescription = await _context.Prescriptions.FirstOrDefaultAsync(p => p.PrescriptionId == id && !p.IsDeleted);
            if (prescription is null)
            {
                TempData["ErrorMessage"] = "Prescription not found.";
                return RedirectToAction(nameof(Index));
            }

            prescription.Status = "Dispensed";
            prescription.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Prescription #{id} marked as Dispensed.";
            return RedirectToAction(nameof(Index));
        }
    }
}