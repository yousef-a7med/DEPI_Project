using Hospital.DAL.DataBase;
using Hospital.PL.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Doctor")]
    public class DoctorPortalController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly HospitalDbContext _context;

        public DoctorPortalController(UserManager<User> userManager, HospitalDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.DoctorSchedules)
                .FirstOrDefaultAsync(d => d.UserID == userId);

            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var mine = _context.Appointments.Where(a => a.DoctorId == doctor.DoctorId);

            var todayList = await mine
                .Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            var upcomingList = await mine
                .Where(a => a.AppointmentDate >= tomorrow)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.StartTime)
                .Take(5)
                .ToListAsync();
            var overdueList = await mine
                .Where(a => a.AppointmentDate < today && a.Status == "Pending")
                .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
                .Take(10)
                .ToListAsync();

            var patientIds = todayList.Concat(upcomingList).Concat(overdueList)
                .Select(a => a.PatientId).Distinct().ToList();
            var patientNames = await _context.Patients
                .Where(p => patientIds.Contains(p.ID))
                .ToDictionaryAsync(p => p.ID, p => p.UserName ?? "Patient");

            AppointmentRow ToRow(Appointment a) => new()
            {
                Id = a.AppointmentId.ToString(),
                PatientName = patientNames.TryGetValue(a.PatientId, out var n) ? n : "Patient",
                Date = a.AppointmentDate.ToString("yyyy-MM-dd"),
                Time = a.StartTime.ToString("hh:mm tt"),
                Status = a.Status
            };

            var vm = new DoctorPortalVM
            {
                DoctorName = doctor.User?.FullName ?? doctor.User?.UserName ?? "Doctor",
                Email = doctor.User?.Email ?? "",
                Specialization = doctor.Specialization,
                LicenseNumber = doctor.LicenseNumber,
                Price = doctor.Price,

                TodayCount = todayList.Count,
                PendingCount = await mine.CountAsync(a => a.Status == "Pending"),
                PatientsCount = await mine.Select(a => a.PatientId).Distinct().CountAsync(),
                CompletedThisMonth = await mine.CountAsync(a =>
                    a.Status == "Completed" && a.AppointmentDate >= monthStart),

                Today = todayList.Select(ToRow).ToList(),
                Upcoming = upcomingList.Select(ToRow).ToList(),
                Overdue = overdueList.Select(ToRow).ToList(),
                Schedule = doctor.DoctorSchedules
                    .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime)
                    .Select(s => new ScheduleRow
                    {
                        Id = s.DoctorScheduleId,
                        Day = s.DayOfWeek.ToString(),
                        Time = $"{s.StartTime:hh\\:mm} - {s.EndTime:hh\\:mm}",
                        IsAvailable = s.IsAvailable
                    }).ToList()
            };

            return View(vm);
        }

        private async Task<(Appointment? appt, string? error)> LoadVisitAppointmentAsync(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return (null, "No doctor profile linked to your account was found.");
            var appt = await _context.Appointments
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

            if (appt is null)
                return (null, "Appointment not found:(");
            if (appt.Status != "Pending")
                return (null, $"This appointment is already {appt.Status}.");
            if (appt.AppointmentDate.Date > DateTime.Today)
                return (null, "You can't start a visit before the appointment day");

            return (appt, null);
        }

        private async Task FillVisitVmAsync(VisitVM vm, Appointment appt)
        {
            vm.AppointmentId = appt.AppointmentId;
            vm.PatientName = appt.Patient?.UserName ?? "Patient";
            vm.DateText = appt.AppointmentDate.ToString("dddd, dd MMM yyyy");
            vm.TimeText = appt.StartTime.ToString("hh:mm tt");
            vm.Medications = await _context.Set<Medication>()
                .Where(m => m.StockQuantity > 0 && (m.ExpiryDate == null || m.ExpiryDate > DateTime.Today))
                .OrderBy(m => m.Name)
                .Select(m => new MedOption { Id = m.MedicationId, Name = m.Name, Stock = m.StockQuantity })
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Visit(int id)
        {
            var (appt, error) = await LoadVisitAppointmentAsync(id);
            if (appt is null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Index));
            }

            var vm = new VisitVM();
            await FillVisitVmAsync(vm, appt);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Visit(int id, VisitVM model)
        {
            var (appt, error) = await LoadVisitAppointmentAsync(id);
            if (appt is null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Index));
            }
            model.Items = (model.Items ?? new()).Where(i => i.MedicationId > 0).ToList();

            if (string.IsNullOrWhiteSpace(model.Diagnosis))
                ModelState.AddModelError(nameof(model.Diagnosis), "Diagnosis is required.");

            foreach (var i in model.Items)
            {
                if (i.Quantity <= 0)
                    ModelState.AddModelError("", "Every medication needs a quantity greater than 0.");
                if (string.IsNullOrWhiteSpace(i.Frequency))
                    ModelState.AddModelError("", "Every medication needs a frequency (e.g. 3 times daily).");
            }

            var medIds = model.Items.Select(i => i.MedicationId).Distinct().ToList();
            if (medIds.Count != model.Items.Count)
                ModelState.AddModelError("", "A medication can't be added twice.");

            var existingCount = await _context.Set<Medication>().CountAsync(m => medIds.Contains(m.MedicationId));
            if (existingCount != medIds.Count)
                ModelState.AddModelError("", "One of the selected medications was not found.");

            if (!ModelState.IsValid)
            {
                await FillVisitVmAsync(model, appt);
                return View(model);
            }
            if (await _context.Set<MedicalRecord>().AnyAsync(r => r.AppointmentId == appt.AppointmentId))
            {
                TempData["ErrorMessage"] = "A medical record already exists for this appointment.";
                return RedirectToAction(nameof(Index));
            }

            var record = new MedicalRecord
            {
                AppointmentId = appt.AppointmentId,
                DoctorId = appt.DoctorId,
                Symptoms = model.Symptoms?.Trim(),
                Diagnosis = model.Diagnosis!.Trim(),
                TreatmentPlan = model.TreatmentPlan?.Trim(),
                Prescriptions = new List<Prescription>()
            };

            if (model.Items.Any())
            {
                record.Prescriptions.Add(new Prescription
                {
                    IssuedDate = DateTime.Now,
                    Status = "Pending",                     
                    Instructions = model.Instructions?.Trim(),
                    PatientId = appt.PatientId,
                    PrescriptionItems = model.Items.Select(i => new PrescriptionItem
                    {
                        MedicationId = i.MedicationId,
                        Quantity = i.Quantity,
                        Frequency = i.Frequency.Trim(),
                        Duration = i.Duration?.Trim()
                    }).ToList()
                });
            }

            _context.Set<MedicalRecord>().Add(record);
            appt.Status = "Completed";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = model.Items.Any()
                ? "Visit completed. Medical record and prescription saved."
                : "Visit completed. Medical record saved.";
            return RedirectToAction(nameof(Index));
        }

     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

       
            var appt = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

            if (appt is null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            if (appt.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Only pending appointments can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            appt.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Appointment cancelled.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Doctor?> GetCurrentDoctorAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Doctors.FirstOrDefaultAsync(d => d.UserID == userId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSlot(DaysOfWeek day, TimeOnly start, TimeOnly end, bool everyDay)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            if (end <= start)
            {
                TempData["ErrorMessage"] = "End time must be after start time.";
                return RedirectToAction(nameof(Index));
            }

            var days = everyDay
                ? System.Enum.GetValues<DaysOfWeek>().ToList()
                : new List<DaysOfWeek> { day };

            int added = 0, skipped = 0;

            foreach (var d in days)
            {
                
                var overlap = await _context.DoctorSchedule.AnyAsync(s =>
                    s.DoctorId == doctor.DoctorId &&
                    s.DayOfWeek == d &&
                    s.StartTime < end &&
                    start < s.EndTime);

                if (overlap)
                {
                    skipped++;
                    continue;
                }

                _context.DoctorSchedule.Add(new DoctorSchedule(d, start, end)
                {
                    DoctorScheduleId = Guid.NewGuid().ToString(),
                    DoctorId = doctor.DoctorId,
                    IsAvailable = true
                });
                added++;
            }

            if (added > 0)
                await _context.SaveChangesAsync();

            if (added == 0)
                TempData["ErrorMessage"] = "No slots added: overlaps with existing slots.";
            else if (skipped > 0)
                TempData["SuccessMessage"] = $"{added} slot(s) added, {skipped} skipped (overlap).";
            else
                TempData["SuccessMessage"] = $"{added} slot(s) added.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(string id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            var slot = await _context.DoctorSchedule
                .FirstOrDefaultAsync(s => s.DoctorScheduleId == id && s.DoctorId == doctor.DoctorId);

            if (slot is null)
            {
                TempData["ErrorMessage"] = "Slot not found.";
                return RedirectToAction(nameof(Index));
            }

            _context.DoctorSchedule.Remove(slot);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Slot deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}