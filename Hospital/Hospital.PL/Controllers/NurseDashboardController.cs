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
        private static readonly HashSet<string> AllowedShifts = new(StringComparer.Ordinal)
        {
            "Morning (8 AM - 4 PM)",
            "Evening (4 PM - 12 AM)",
            "Night (12 AM - 8 AM)"
        };

        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly HospitalDbContext _context;

        public NurseDashboardController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            HospitalDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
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
                        LicenseNumber = "-",
                        CreatedOn = DateTime.Now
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

            // Today's active appointments (exclude Cancelled & Deleted)
            var todayAppts = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Where(a => !a.IsDeleted
                         && a.Status != "Cancelled"
                         && a.AppointmentDate >= today
                         && a.AppointmentDate < tomorrow
                         && (a.NurseId == nurse.NurseId || a.NurseId == null))
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            var upcomingAppts = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Where(a => !a.IsDeleted
                         && a.Status != "Cancelled"
                         && a.AppointmentDate >= tomorrow
                         && a.NurseId == nurse.NurseId)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Take(5)
                .ToListAsync();

            // Privacy: ONLY prescriptions for patients whose appointments this nurse is assisting
            var assistedPatientIds = await _context.Appointments
                .Where(a => !a.IsDeleted && a.NurseId == nurse.NurseId && a.PatientId != null)
                .Select(a => a.PatientId!)
                .Distinct()
                .ToListAsync();

            var prescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.MedicalRecord).ThenInclude(m => m!.Appointment).ThenInclude(a => a!.Patient)
                .Include(p => p.PrescriptionItems).ThenInclude(i => i.Medication)
                .Where(p => !p.IsDeleted && (
                    (p.PatientId != null && assistedPatientIds.Contains(p.PatientId)) ||
                    (p.MedicalRecord != null && p.MedicalRecord.Appointment != null && (
                        p.MedicalRecord.Appointment.NurseId == nurse.NurseId ||
                        (p.MedicalRecord.Appointment.PatientId != null && assistedPatientIds.Contains(p.MedicalRecord.Appointment.PatientId))
                    ))
                ))
                .OrderByDescending(p => p.IssuedDate)
                .Take(20)
                .ToListAsync();

            var records = await _context.MedicalRecords
                .Include(r => r.Appointment).ThenInclude(a => a!.Patient)
                .Where(r => !r.IsDeleted && (
                    r.NurseId == nurse.NurseId ||
                    (r.Appointment != null && r.Appointment.NurseId == nurse.NurseId)
                ))
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .ToListAsync();

            NurseAppointmentRow ToApptRow(Appointment a, bool isToday)
            {
                var isMine = a.NurseId == nurse.NurseId;
                var isActiveStatus = a.Status == "Pending" || a.Status == "Checked-in";
                return new NurseAppointmentRow
                {
                    AppointmentId = a.AppointmentId,
                    PatientName = a.Patient?.UserName ?? "Patient",
                    BloodType = a.Patient != null ? a.Patient.BloodType.ToString() : "-",
                    Allergies = string.IsNullOrWhiteSpace(a.Patient?.Allergies) ? "None" : a.Patient!.Allergies,
                    DoctorName = a.Doctor?.User?.FullName ?? a.Doctor?.User?.UserName ?? "Doctor",
                    Date = a.AppointmentDate.ToString("yyyy-MM-dd"),
                    Time = a.StartTime.ToString("hh:mm tt"),
                    Status = a.Status,
                    IsAssignedToMe = isMine,
                    CanAssist = isToday && a.NurseId == null && isActiveStatus,
                    CanRelease = isMine && isActiveStatus,
                    CanCheckIn = false
                };
            }

            var vm = new NursePortalVM
            {
                NurseId = nurse.NurseId,
                NurseName = nurse.User?.FullName ?? nurse.User?.UserName ?? "Nurse",
                Email = nurse.User?.Email ?? "",
                Department = string.IsNullOrWhiteSpace(nurse.Department) ? "General" : nurse.Department,
                Shift = string.IsNullOrWhiteSpace(nurse.Shift) ? "Morning (8 AM - 4 PM)" : nurse.Shift,
                LicenseNumber = string.IsNullOrWhiteSpace(nurse.LicenseNumber) ? "-" : nurse.LicenseNumber,

                TodayAppointmentsCount = todayAppts.Count,
                PendingPrescriptionsCount = prescriptions.Count(p => p.Status == "Pending"),
                TotalPrescriptionsCount = prescriptions.Count,
                MedicalRecordsCount = await _context.MedicalRecords.CountAsync(r => !r.IsDeleted && (r.NurseId == nurse.NurseId || (r.Appointment != null && r.Appointment.NurseId == nurse.NurseId))),

                TodayAppointments = todayAppts.Select(a => ToApptRow(a, true)).ToList(),
                UpcomingAppointments = upcomingAppts.Select(a => ToApptRow(a, false)).ToList(),
                Prescriptions = prescriptions.Select(p => new NursePrescriptionRow
                {
                    PrescriptionId = p.PrescriptionId,
                    PatientName = p.Patient?.UserName ?? p.MedicalRecord?.Appointment?.Patient?.UserName ?? "Patient",
                    IssuedDate = p.IssuedDate.ToString("yyyy-MM-dd"),
                    Status = p.Status ?? "Pending",
                    Instructions = string.IsNullOrWhiteSpace(p.Instructions) ? "-" : p.Instructions,
                    ItemsCount = p.PrescriptionItems?.Count ?? 0,
                    ItemsSummary = p.PrescriptionItems != null && p.PrescriptionItems.Any()
                        ? string.Join(", ", p.PrescriptionItems.Select(i => $"{i.Medication?.Name ?? "Med"} x{i.Quantity}"))
                        : "No items"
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

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var vm = new NursePortalVM
            {
                NurseName = nurse.User?.FullName ?? nurse.User?.UserName ?? "Nurse",
                Department = nurse.Department ?? "-",
                Shift = nurse.Shift ?? "Morning (8 AM - 4 PM)",
                LicenseNumber = nurse.LicenseNumber ?? "-"
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateShift(string fullName, string shift, string department)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var cleanShift = shift?.Trim() ?? "";
            if (!AllowedShifts.Contains(cleanShift))
            {
                TempData["ErrorMessage"] = "Invalid shift selected. Please choose one of the 3 allowed shifts.";
                return RedirectToAction(nameof(Profile));
            }

            var cleanName = fullName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(cleanName))
            {
                TempData["ErrorMessage"] = "Full name is required.";
                return RedirectToAction(nameof(Profile));
            }

            if (nurse.User != null && !string.Equals(nurse.User.FullName, cleanName, StringComparison.Ordinal))
            {
                nurse.User.FullName = cleanName;
                var nameResult = await _userManager.UpdateAsync(nurse.User);
                if (!nameResult.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" ", nameResult.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Profile));
                }
                await _signInManager.RefreshSignInAsync(nurse.User);
            }

            nurse.Shift = cleanShift;

            if (!string.IsNullOrWhiteSpace(department))
                nurse.Department = department.Trim();

            nurse.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssistAppointment(int id)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var appt = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == id && !a.IsDeleted);

            if (appt is null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            if (appt.AppointmentDate.Date != DateTime.Today)
            {
                TempData["ErrorMessage"] = "You can only assist today's appointments.";
                return RedirectToAction(nameof(Index));
            }

            if (appt.Status != "Pending" && appt.Status != "Checked-in")
            {
                TempData["ErrorMessage"] = $"Cannot assist an appointment with status '{appt.Status}'.";
                return RedirectToAction(nameof(Index));
            }

            if (appt.NurseId != null && appt.NurseId != nurse.NurseId)
            {
                TempData["ErrorMessage"] = "This appointment is already assigned to another nurse.";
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
        public async Task<IActionResult> ReleaseAppointment(int id)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var appt = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == id && !a.IsDeleted);

            if (appt is null || appt.NurseId != nurse.NurseId)
            {
                TempData["ErrorMessage"] = "You can only release appointments assigned to you.";
                return RedirectToAction(nameof(Index));
            }

            if (appt.Status != "Pending" && appt.Status != "Checked-in")
            {
                TempData["ErrorMessage"] = $"Cannot release an appointment with status '{appt.Status}'.";
                return RedirectToAction(nameof(Index));
            }

            appt.NurseId = null;
            appt.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Appointment released successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DispensePrescription(int id)
        {
            var nurse = await GetCurrentNurseAsync();
            if (nurse is null)
                return NotFound("No nurse profile linked to your account was found.");

            var assistedPatientIds = await _context.Appointments
                .Where(a => !a.IsDeleted && a.NurseId == nurse.NurseId && a.PatientId != null)
                .Select(a => a.PatientId!)
                .Distinct()
                .ToListAsync();

            var prescription = await _context.Prescriptions
                .Include(p => p.PrescriptionItems)
                .ThenInclude(i => i.Medication)
                .FirstOrDefaultAsync(p => p.PrescriptionId == id && !p.IsDeleted);

            if (prescription is null)
            {
                TempData["ErrorMessage"] = "Prescription not found.";
                return RedirectToAction(nameof(Index));
            }

            if (prescription.PatientId == null || !assistedPatientIds.Contains(prescription.PatientId))
            {
                TempData["ErrorMessage"] = "You can only dispense prescriptions for patients you are assisting.";
                return RedirectToAction(nameof(Index));
            }

            if (prescription.Status == "Dispensed")
            {
                TempData["ErrorMessage"] = $"Prescription #{id} is already dispensed.";
                return RedirectToAction(nameof(Index));
            }

            var items = prescription.PrescriptionItems?.Where(i => !i.IsDeleted).ToList() ?? new();
            // Validate stock first (atomic — nothing changes if any medication is insufficient)
            foreach (var item in items)
            {
                if (item.Medication == null)
                    continue;

                if (item.Quantity <= 0)
                    continue;

                if (item.Medication.StockQuantity < item.Quantity)
                {
                    TempData["ErrorMessage"] = $"Insufficient stock for '{item.Medication.Name}' (available: {item.Medication.StockQuantity}, needed: {item.Quantity}).";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Deduct stock from Medications inventory
            foreach (var item in items)
            {
                if (item.Medication != null && item.Quantity > 0)
                {
                    item.Medication.StockQuantity -= item.Quantity;
                    item.Medication.ModifiedOn = DateTime.Now;
                }
            }

            prescription.Status = "Dispensed";
            prescription.ModifiedOn = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Prescription #{id} dispensed and medication stock updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["ErrorMessage"] = "Please fill in the current and new password.";
                return RedirectToAction(nameof(Profile));
            }

            if (newPassword != confirmPassword)
            {
                TempData["ErrorMessage"] = "New password and confirmation do not match.";
                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(Profile));
        }
    }
}
