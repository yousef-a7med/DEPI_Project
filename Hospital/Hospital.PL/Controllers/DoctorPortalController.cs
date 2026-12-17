using Hospital.DAL.DataBase;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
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
        private readonly SignInManager<User> _signInManager;
        private readonly HospitalDbContext _context;

        public DoctorPortalController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            HospitalDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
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

            // مواعيد قديمة لسه Pending (فاتت من غير كشف)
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

        // =====================================================
        //            إنهاء الكشف + كتابة الوصفة
        // =====================================================

        // بيرجع الموعد لو بتاع الدكتور الحالي وينفع يتكشف عليه، وإلا رسالة الخطأ
        private async Task<(Appointment? appt, string? error)> LoadVisitAppointmentAsync(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return (null, "No doctor profile linked to your account was found.");

            // بيدور في مواعيد الدكتور الحالي بس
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

            // الأدوية اللي ليها مخزون ومش منتهية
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

            // الصفوف الفاضية (من غير دوا) بنتجاهلها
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

            // مينفعش يتعمل سجل طبي تاني لنفس الموعد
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
                    Status = "Pending",                     // الصيدلي هيغيرها لما يصرف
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

            // SaveChanges واحدة = transaction واحدة: السجل والوصفة والبنود وحالة الموعد مع بعض
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = model.Items.Any()
                ? "Visit completed. Medical record and prescription saved."
                : "Visit completed. Medical record saved.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- إلغاء موعد ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            // بيدور في مواعيد الدكتور الحالي بس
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

        // =====================================================
        //                    سجلات مرضاي
        // =====================================================

        // قايمة المرضى اللي ليهم مواعيد عند الدكتور الحالي
        [HttpGet]
        public async Task<IActionResult> Patients()
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            var stats = await _context.Appointments
                .Where(a => a.DoctorId == doctor.DoctorId && a.PatientId != null)
                .GroupBy(a => a.PatientId)
                .Select(g => new
                {
                    PatientId = g.Key,
                    Total = g.Count(),
                    Completed = g.Count(a => a.Status == "Completed"),
                    Last = g.Max(a => a.AppointmentDate)
                })
                .ToListAsync();

            var ids = stats.Select(x => x.PatientId!).ToList();
            var patients = await _context.Patients
                .Where(p => ids.Contains(p.ID))
                .ToDictionaryAsync(p => p.ID);

            var vm = new PatientsListVM
            {
                Patients = stats
                    .OrderByDescending(x => x.Last)
                    .Select(x => new PatientRow
                    {
                        Id = x.PatientId!,
                        Name = patients.TryGetValue(x.PatientId!, out var pt) ? (pt.UserName ?? "Patient") : "Patient",
                        Email = patients.TryGetValue(x.PatientId!, out var pt2) ? (pt2.Email ?? "") : "",
                        TotalAppointments = x.Total,
                        CompletedVisits = x.Completed,
                        LastAppointment = x.Last.ToString("yyyy-MM-dd")
                    }).ToList()
            };

            return View(vm);
        }

        // السجل الطبي لمريض معين (الكشوفات اللي الدكتور ده عملها بس)
        [HttpGet]
        public async Task<IActionResult> PatientHistory(string id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            // لازم يكون للمريض ده موعد عند الدكتور الحالي، وإلا مينفعش يشوف بياناته
            var hasRelation = await _context.Appointments
                .AnyAsync(a => a.DoctorId == doctor.DoctorId && a.PatientId == id);

            var patient = hasRelation
                ? await _context.Patients.FirstOrDefaultAsync(p => p.ID == id)
                : null;

            if (patient is null)
            {
                TempData["ErrorMessage"] = "Patient not found.";
                return RedirectToAction(nameof(Patients));
            }

            var records = await _context.Set<MedicalRecord>()
                .Include(r => r.Appointment)
                .Include(r => r.Prescriptions)
                    .ThenInclude(p => p.PrescriptionItems)
                        .ThenInclude(i => i.Medication)
                .Where(r => r.DoctorId == doctor.DoctorId &&
                            r.Appointment != null && r.Appointment.PatientId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var vm = new PatientHistoryVM
            {
                Id = patient.ID,
                Name = patient.UserName ?? "Patient",
                Email = patient.Email ?? "",
                Gender = $"{patient.Gender}",
                BloodType = $"{patient.BloodType}".Replace("_Positive", "+").Replace("_Negative", "-"),
                Allergies = patient.Allergies ?? "",
                BirthDate = $"{patient.BirthDate:yyyy-MM-dd}",
                Records = records.Select(r => new RecordVM
                {
                    Date = r.CreatedAt.ToString("dddd, dd MMM yyyy - hh:mm tt"),
                    Symptoms = r.Symptoms ?? "",
                    Diagnosis = r.Diagnosis ?? "",
                    TreatmentPlan = r.TreatmentPlan ?? "",
                    Prescriptions = (r.Prescriptions ?? new List<Prescription>()).Select(rx => new RecordPrescriptionVM
                    {
                        Status = rx.Status ?? "",
                        Instructions = rx.Instructions ?? "",
                        Items = (rx.PrescriptionItems ?? new List<PrescriptionItem>()).Select(i => new RxItemVM
                        {
                            Medication = i.Medication?.Name ?? "Unknown",
                            Quantity = i.Quantity,
                            Frequency = i.Frequency,
                            Duration = i.Duration ?? ""
                        }).ToList()
                    }).ToList()
                }).ToList()
            };

            return View(vm);
        }

        // =====================================================
        //                    الملف الشخصي
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = _userManager.GetUserId(User);
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserID == userId);

            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            return View(new DoctorProfileVM
            {
                FullName = doctor.User?.FullName ?? "",
                Specialization = doctor.Specialization,
                Price = doctor.Price,
                Email = doctor.User?.Email,
                UserName = doctor.User?.UserName,
                LicenseNumber = doctor.LicenseNumber
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(DoctorProfileVM model)
        {
            var userId = _userManager.GetUserId(User);
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserID == userId);

            if (doctor is null || doctor.User is null)
                return NotFound("No doctor profile linked to your account was found.");

            // الحقول اللي للعرض بس بناخدها من الداتابيز (مش من الفورم)
            model.Email = doctor.User.Email;
            model.UserName = doctor.User.UserName;
            model.LicenseNumber = doctor.LicenseNumber;

            if (!ModelState.IsValid)
                return View(model);

            doctor.Specialization = model.Specialization.Trim();
            doctor.Price = model.Price;
            doctor.User.FullName = model.FullName.Trim();

            // UserManager.UpdateAsync بيحفظ في نفس الـ DbContext، فبيحفظ بيانات الدكتور معاها
            var result = await _userManager.UpdateAsync(doctor.User);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors)
                    ModelState.AddModelError("", e.Description);
                return View(model);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Profile updated.";
            return RedirectToAction(nameof(Profile));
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
                TempData["ErrorMessage"] = "Please fill in the current and the new password.";
                return RedirectToAction(nameof(Profile));
            }

            if (newPassword != confirmPassword)
            {
                TempData["ErrorMessage"] = "New password and confirmation do not match.";
                return RedirectToAction(nameof(Profile));
            }

            // بيتحقق من الباسورد الحالي وبيطبّق قواعد الباسورد بتاعة الـ Identity
            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            // عشان الدكتور ميتفصلش من الجلسة بعد تغيير الباسورد
            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // ---------- جلب الدكتور الحالي ----------
        private async Task<Doctor?> GetCurrentDoctorAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Doctors.FirstOrDefaultAsync(d => d.UserID == userId);
        }

        // ---------- إضافة فترة (يوم واحد أو كل الأيام) ----------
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

            // لو "كل يوم" مختار: نضيف نفس الفترة لكل أيام الأسبوع
            var days = everyDay
                ? System.Enum.GetValues<DaysOfWeek>().ToList()
                : new List<DaysOfWeek> { day };

            int added = 0, skipped = 0;

            foreach (var d in days)
            {
                // منع التداخل مع فترة موجودة لنفس الدكتور في نفس اليوم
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

        // ---------- حذف فترة ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(string id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            // بيدور في فترات الدكتور الحالي بس، فمحدش يقدر يحذف فترة دكتور تاني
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