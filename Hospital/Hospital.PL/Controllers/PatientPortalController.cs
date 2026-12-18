using System.Globalization;
using Hospital.BLL.ModelVM.Patients;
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
    [Authorize(Roles = "Patient")]
    public class PatientPortalController : Controller
    {
        private readonly IPatientService _patientService;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly HospitalDbContext _context;

        public PatientPortalController(
            IPatientService patientService,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            HospitalDbContext context)
        {
            _patientService = patientService;
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            return await _userManager.GetUserAsync(User);
        }

        private async Task<GetAllPatientVM?> GetCurrentPatientVmAsync(User? currentUser)
        {
            if (currentUser is null)
                return null;

            var allPatients = _patientService.GetAll().Item3;
            return allPatients?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));
        }

        private async Task<string?> ResolvePatientEntityIdAsync(User currentUser, GetAllPatientVM? patientVm)
        {
            var patientEntity = await _context.Patients.FirstOrDefaultAsync(p =>
                p.UserID == currentUser.Id ||
                p.ID == currentUser.Id ||
                (patientVm != null && p.ID == patientVm.Id) ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            return patientEntity?.ID ?? patientVm?.Id;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await GetCurrentUserAsync();
            var patient = await GetCurrentPatientVmAsync(currentUser);

            ViewBag.FullName = patient?.UserName ?? currentUser?.UserName ?? User?.Identity?.Name ?? "";
            ViewBag.Email = patient?.Email ?? currentUser?.Email ?? "";
            ViewBag.BloodType = patient?.BloodType.ToString() ?? "";
            ViewBag.Allergies = patient?.Allergies ?? "";
            ViewBag.BirthDate = (patient != null && patient.BirthDate != default)
                ? patient.BirthDate.ToString("yyyy-MM-dd")
                : "";
            ViewBag.Gender = patient?.Gender.ToString() ?? "";

            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.DoctorSchedules)
                .ToListAsync();

            ViewBag.DoctorsCount = doctors.Count;

            var patientId = currentUser != null
                ? await ResolvePatientEntityIdAsync(currentUser, patient)
                : null;

            var myAppointments = string.IsNullOrWhiteSpace(patientId)
                ? new List<Appointment>()
                : await _context.Appointments
                    .Include(a => a.Doctor).ThenInclude(d => d!.User)
                    .Where(a => a.PatientId == patientId && a.Status != "Cancelled")
                    .OrderByDescending(a => a.AppointmentDate)
                    .ThenByDescending(a => a.StartTime)
                    .ToListAsync();

            ViewBag.MyAppointments = myAppointments;
            ViewBag.BookedDoctorIds = myAppointments
                .Where(a => !string.IsNullOrWhiteSpace(a.DoctorId))
                .Select(a => a.DoctorId!)
                .ToHashSet();

            return View(doctors);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(
            string FullName,
            string Email,
            string BloodType,
            string Allergies,
            DateTime? BirthDate,
            string genderValue)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var patient = await GetCurrentPatientVmAsync(currentUser);
            if (patient is null)
            {
                TempData["ErrorMessage"] = "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            var hasBlood = Enum.TryParse<BloodType>(BloodType, true, out var parsedBloodType);
            var hasGender = Enum.TryParse<Gender>(genderValue, true, out var parsedGender);

            var vm = new EditPatientVM
            {
                ID = patient.Id,
                UserName = string.IsNullOrWhiteSpace(FullName) ? patient.UserName : FullName.Trim(),
                Email = string.IsNullOrWhiteSpace(Email) ? patient.Email : Email.Trim(),
                BloodType = hasBlood ? parsedBloodType : patient.BloodType,
                Allergies = string.IsNullOrWhiteSpace(Allergies) ? (patient.Allergies ?? "None") : Allergies.Trim(),
                BirthDate = (BirthDate.HasValue && BirthDate.Value != default) ? BirthDate.Value : patient.BirthDate,
                Gender = hasGender ? parsedGender : patient.Gender
            };

            var result = _patientService.Edit(vm);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2 ?? "Failed to update profile.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(Email) && Email.Trim() != currentUser.Email)
            {
                var newEmail = Email.Trim();
                var setEmail = await _userManager.SetEmailAsync(currentUser, newEmail);
                var setUserName = await _userManager.SetUserNameAsync(currentUser, newEmail);
                if (!setEmail.Succeeded || !setUserName.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ",
                        setEmail.Errors.Concat(setUserName.Errors).Select(e => e.Description));
                    return RedirectToAction(nameof(Index));
                }

                var updateUser = await _userManager.UpdateAsync(currentUser);
                if (!updateUser.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ", updateUser.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Index));
                }

                await _signInManager.RefreshSignInAsync(currentUser);
            }

            TempData["SuccessMessage"] = "Your profile has been updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMyAccount()
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var patient = await GetCurrentPatientVmAsync(currentUser);
            if (patient != null)
            {
                var deleteResult = _patientService.Delete(patient.Id);
                if (!deleteResult.Item1)
                {
                    TempData["ErrorMessage"] = deleteResult.Item2 ?? "Failed to delete patient profile.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await _signInManager.SignOutAsync();
            await _userManager.DeleteAsync(currentUser);

            return RedirectToAction("Login", "Account");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int appointmentId)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var patientVm = await GetCurrentPatientVmAsync(currentUser);
            var patientId = await ResolvePatientEntityIdAsync(currentUser, patientVm);

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId && a.PatientId == patientId);

            if (appointment is null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Appointment cancelled successfully.";
            return RedirectToAction(nameof(Index));
        }

        // =====================================================
        //                    الحجز (الجديد)
        // =====================================================

        private static readonly TimeSpan SlotLength = TimeSpan.FromHours(1);

        // الـ enum بتاعك بيبدأ بالسبت، فلازم نحوله صراحةً (مش cast مباشر)
        private static System.DayOfWeek ToSystemDay(DaysOfWeek d) => d switch
        {
            DaysOfWeek.Saturday => System.DayOfWeek.Saturday,
            DaysOfWeek.Sunday => System.DayOfWeek.Sunday,
            DaysOfWeek.Monday => System.DayOfWeek.Monday,
            DaysOfWeek.Tuesday => System.DayOfWeek.Tuesday,
            DaysOfWeek.Wednesday => System.DayOfWeek.Wednesday,
            DaysOfWeek.Thursday => System.DayOfWeek.Thursday,
            _ => System.DayOfWeek.Friday
        };

        // أقرب 4 تواريخ لنفس اليوم (بما فيهم النهارده لو هو نفس اليوم)
        private static List<DateTime> UpcomingDates(DaysOfWeek day, int count = 4)
        {
            var target = ToSystemDay(day);
            var today = DateTime.Today;
            var first = today.AddDays(((int)target - (int)today.DayOfWeek + 7) % 7);
            return Enumerable.Range(0, count).Select(i => first.AddDays(7 * i)).ToList();
        }

        private static string Fmt(TimeSpan t) => DateTime.Today.Add(t).ToString("hh:mm tt", CultureInfo.InvariantCulture);

        // الخطوة 1: صفحة اختيار التاريخ والساعة
        [HttpGet]
        public async Task<IActionResult> Book(string scheduleId, string? date)
        {
            var schedule = await _context.DoctorSchedule
                .Include(s => s.Doctor).ThenInclude(d => d!.User)
                .FirstOrDefaultAsync(s => s.DoctorScheduleId == scheduleId && s.IsAvailable);

            if (schedule?.Doctor is null)
            {
                TempData["ErrorMessage"] = "Selected schedule slot was not found.";
                return RedirectToAction(nameof(Index));
            }

            var dates = UpcomingDates(schedule.DayOfWeek);
            var selected = dates.FirstOrDefault(d => d.ToString("yyyy-MM-dd") == date);
            if (selected == default) selected = dates[0];

            // الساعات المحجوزة بالفعل عند الدكتور في اليوم ده
            var dayStart = selected.Date;
            var dayEnd = dayStart.AddDays(1);
            var booked = await _context.Appointments
                .Where(a => a.DoctorId == schedule.DoctorId &&
                            a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                            a.Status != "Cancelled")
                .Select(a => new { a.StartTime, a.EndTime })
                .ToListAsync();

            // توليد ساعات الفترة: كل ساعة موعد
            var slots = new List<SlotOption>();
            var cur = schedule.StartTime.ToTimeSpan();
            var windowEnd = schedule.EndTime.ToTimeSpan();
            var now = DateTime.Now;

            while (cur + SlotLength <= windowEnd)
            {
                // لو التاريخ النهارده، نخفي الساعات اللي عدّت
                var passed = selected.Date == now.Date && cur <= now.TimeOfDay;
                if (!passed)
                {
                    slots.Add(new SlotOption
                    {
                        Value = cur.ToString(@"hh\:mm"),
                        Label = $"{Fmt(cur)} - {Fmt(cur + SlotLength)}",
                        // الساعة تعتبر محجوزة لو أي موعد (حتى القديم الطويل) بيتداخل معاها
                        Taken = booked.Any(b => b.StartTime.TimeOfDay < cur + SlotLength &&
                                                cur < b.EndTime.TimeOfDay)
                    });
                }
                cur += SlotLength;
            }

            var vm = new BookSlotVM
            {
                ScheduleId = schedule.DoctorScheduleId,
                DoctorName = schedule.Doctor.User?.FullName ?? schedule.Doctor.User?.UserName ?? "Doctor",
                Specialization = schedule.Doctor.Specialization,
                DayName = schedule.DayOfWeek.ToString(),
                WindowText = $"{Fmt(schedule.StartTime.ToTimeSpan())} to {Fmt(windowEnd)}",
                Dates = dates.Select(d => d.ToString("yyyy-MM-dd")).ToList(),
                SelectedDate = selected.ToString("yyyy-MM-dd"),
                Slots = slots
            };

            return View(vm);
        }

        // الخطوة 2: تأكيد الحجز (كل التحققات هنا، مش بنثق في اللي جاي من الفورم)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(string scheduleId, string date, string time)
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var patientVm = await GetCurrentPatientVmAsync(currentUser);
            var patientId = await ResolvePatientEntityIdAsync(currentUser, patientVm);
            if (string.IsNullOrWhiteSpace(patientId))
            {
                TempData["ErrorMessage"] = "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            var schedule = await _context.DoctorSchedule
                .FirstOrDefaultAsync(s => s.DoctorScheduleId == scheduleId && s.IsAvailable);

            if (schedule is null || string.IsNullOrWhiteSpace(schedule.DoctorId))
            {
                TempData["ErrorMessage"] = "Selected schedule slot was not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
                !TimeSpan.TryParse(time, CultureInfo.InvariantCulture, out var t))
            {
                TempData["ErrorMessage"] = "Invalid date or time.";
                return RedirectToAction(nameof(Book), new { scheduleId });
            }

            // التاريخ لازم يكون من التواريخ المسموحة لنفس يوم الجدول
            if (!UpcomingDates(schedule.DayOfWeek).Contains(day.Date))
            {
                TempData["ErrorMessage"] = "This date is not available for the selected schedule.";
                return RedirectToAction(nameof(Book), new { scheduleId });
            }

            // الساعة لازم تكون جوه فترة الدكتور وعلى نظام الساعة
            var winStart = schedule.StartTime.ToTimeSpan();
            var winEnd = schedule.EndTime.ToTimeSpan();
            if (t < winStart || t + SlotLength > winEnd || (t - winStart).TotalMinutes % 60 != 0)
            {
                TempData["ErrorMessage"] = "The selected time is outside the doctor's working hours.";
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            var startDateTime = day.Date.Add(t);
            var endDateTime = startDateTime.Add(SlotLength);

            if (startDateTime <= DateTime.Now)
            {
                TempData["ErrorMessage"] = "You can't book a time in the past.";
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            // منع تكرار الحجز: الدكتور مش فاضي في الميعاد ده
            var doctorBusy = await _context.Appointments.AnyAsync(a =>
                a.DoctorId == schedule.DoctorId &&
                a.StartTime < endDateTime && startDateTime < a.EndTime &&
                a.Status != "Cancelled");

            if (doctorBusy)
            {
                TempData["ErrorMessage"] = "Sorry, this time was just booked. Please choose another one.";
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            // ومنع المريض يحجز مع دكتورين في نفس الوقت
            var patientBusy = await _context.Appointments.AnyAsync(a =>
                a.PatientId == patientId &&
                a.StartTime < endDateTime && startDateTime < a.EndTime &&
                a.Status != "Cancelled");

            if (patientBusy)
            {
                TempData["ErrorMessage"] = "You already have an appointment at this time.";
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            var appointment = new Appointment
            {
                DoctorId = schedule.DoctorId,
                PatientId = patientId,
                AppointmentDate = day.Date,
                StartTime = startDateTime,
                EndTime = endDateTime,
                Status = "Pending"
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Your appointment is booked on {day:dddd, dd MMM yyyy} at {Fmt(t)}.";
            return RedirectToAction(nameof(Index));
        }

        // =====================================================
        //            سجلي الطبي (المريض يشوف التشخيص والوصفة)
        // =====================================================
        public async Task<IActionResult> MyRecords()
        {
            var currentUser = await GetCurrentUserAsync();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var patientVm = await GetCurrentPatientVmAsync(currentUser);
            var patientId = await ResolvePatientEntityIdAsync(currentUser, patientVm);

            var patient = string.IsNullOrWhiteSpace(patientId)
                ? null
                : await _context.Patients.FirstOrDefaultAsync(p => p.ID == patientId);

            if (patient is null)
            {
                TempData["ErrorMessage"] = "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            // كشوفات المريض ده هو بس (من أي دكتور)
            var records = await _context.Set<MedicalRecord>()
                .Include(r => r.Appointment)
                .Include(r => r.Doctor).ThenInclude(d => d!.User)
                .Include(r => r.Prescriptions)
                    .ThenInclude(p => p.PrescriptionItems)
                        .ThenInclude(i => i.Medication)
                .Where(r => r.Appointment != null && r.Appointment.PatientId == patient.ID)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var vm = new PatientHistoryVM
            {
                Id = patient.ID,
                Name = patient.UserName ?? "",
                Email = patient.Email ?? "",
                Gender = $"{patient.Gender}",
                BloodType = $"{patient.BloodType}".Replace("_Positive", "+").Replace("_Negative", "-"),
                Allergies = patient.Allergies ?? "",
                BirthDate = $"{patient.BirthDate:yyyy-MM-dd}",
                Records = records.Select(r => new RecordVM
                {
                    Date = r.CreatedAt.ToString("dddd, dd MMM yyyy - hh:mm tt"),
                    DoctorName = r.Doctor?.User?.FullName ?? r.Doctor?.User?.UserName ?? "Doctor",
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

        public async Task<IActionResult> MyProfile()
        {
            var currentUser = await GetCurrentUserAsync();
            var patient = await GetCurrentPatientVmAsync(currentUser);
            if (patient is null)
                return NotFound("No patient profile linked to your account was found.");

            return View(patient);
        }
    }
}