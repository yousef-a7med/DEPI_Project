using System.Globalization;
using Hospital.BLL.ModelVM.Patients;
using Hospital.BLL.Service.Abstraction;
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
        private readonly IPatientService patientService;
        private readonly HospitalDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        private static readonly TimeSpan SlotLength = TimeSpan.FromHours(1);

        public PatientPortalController(
            IPatientService patientService,
            HospitalDbContext context,
            UserManager<User> userManager,
            SignInManager<User> signInManager)
        {
            this.patientService = patientService;
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        private string? ResolvePatientEntityId(User currentUser, GetAllPatientVM? patientVm)
        {
            var patientEntity = _context.Patients.FirstOrDefault(p =>
                p.UserID == currentUser.Id ||
                p.ID == currentUser.Id ||
                (patientVm != null && p.ID == patientVm.Id) ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            return patientEntity?.ID ?? patientVm?.Id;
        }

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

        private static List<DateTime> UpcomingDates(DaysOfWeek day, int count = 4)
        {
            var target = ToSystemDay(day);
            var today = DateTime.Today;
            var first = today.AddDays(((int)target - (int)today.DayOfWeek + 7) % 7);
            return Enumerable.Range(0, count).Select(i => first.AddDays(7 * i)).ToList();
        }

        private static string Fmt(TimeSpan t) =>
            DateTime.Today.Add(t).ToString("hh:mm tt", CultureInfo.InvariantCulture);

        public IActionResult Index()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            var allResult = patientService.GetAll();
            var patient = currentUser is null
                ? null
                : allResult.Item3?.FirstOrDefault(p =>
                    p.Id == currentUser.Id ||
                    (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            ViewBag.FullName = patient?.UserName ?? currentUser?.UserName ?? User?.Identity?.Name ?? "";
            ViewBag.Email = patient?.Email ?? currentUser?.Email ?? "";
            ViewBag.BloodType = patient?.BloodType.ToString() ?? "";
            ViewBag.Allergies = patient?.Allergies ?? "";
            ViewBag.BirthDate = (patient != null && patient.BirthDate != default)
                ? patient.BirthDate.ToString("yyyy-MM-dd")
                : "";
            ViewBag.Gender = patient?.Gender.ToString() ?? "";

            var doctors = _context.Doctors
                .Include(d => d.User)
                .Include(d => d.DoctorSchedules)
                .ToList();

            ViewBag.DoctorsCount = doctors.Count;

            var patientId = currentUser != null
                ? ResolvePatientEntityId(currentUser, patient)
                : null;

            var myAppointments = string.IsNullOrWhiteSpace(patientId)
                ? new List<Appointment>()
                : _context.Appointments
                    .Include(a => a.Doctor).ThenInclude(d => d!.User)
                    .Where(a => a.PatientId == patientId && a.Status != "Cancelled")
                    .OrderByDescending(a => a.AppointmentDate)
                    .ThenByDescending(a => a.StartTime)
                    .ToList();

            ViewBag.MyAppointments = myAppointments;
            ViewBag.BookedDoctorIds = myAppointments
                .Where(a => !string.IsNullOrWhiteSpace(a.DoctorId))
                .Select(a => a.DoctorId!)
                .ToHashSet();

            return View(doctors);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(
            string FullName,
            string Email,
            string BloodType,
            string Allergies,
            DateTime? BirthDate,
            string genderValue)
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patient = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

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

            var result = patientService.Edit(vm);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2 ?? "Failed to update profile.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(Email) && Email.Trim() != currentUser.Email)
            {
                var newEmail = Email.Trim();
                var setEmail = _userManager.SetEmailAsync(currentUser, newEmail).GetAwaiter().GetResult();
                var setUserName = _userManager.SetUserNameAsync(currentUser, newEmail).GetAwaiter().GetResult();
                if (!setEmail.Succeeded || !setUserName.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ",
                        setEmail.Errors.Concat(setUserName.Errors).Select(e => e.Description));
                    return RedirectToAction(nameof(Index));
                }

                var updateUser = _userManager.UpdateAsync(currentUser).GetAwaiter().GetResult();
                if (!updateUser.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ", updateUser.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Index));
                }

                _signInManager.RefreshSignInAsync(currentUser).GetAwaiter().GetResult();
            }

            TempData["SuccessMessage"] = "Your profile has been updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteMyAccount()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patient = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            if (patient != null)
            {
                var linkedUserId = _context.Patients
                    .Where(p => p.ID == patient.Id)
                    .Select(p => p.UserID)
                    .FirstOrDefault();

                var deleteResult = patientService.Delete(patient.Id);
                if (!deleteResult.Item1)
                {
                    TempData["ErrorMessage"] = deleteResult.Item2 ?? "Failed to delete patient profile.";
                    return RedirectToAction(nameof(Index));
                }

                if (!string.IsNullOrWhiteSpace(linkedUserId))
                {
                    var stillUsedByPatient = _context.Patients.Any(p => p.UserID == linkedUserId);
                    if (!stillUsedByPatient)
                    {
                        var linkedUser = _userManager.FindByIdAsync(linkedUserId).GetAwaiter().GetResult();
                        if (linkedUser != null && linkedUser.Id != currentUser.Id)
                        {
                            _userManager.DeleteAsync(linkedUser).GetAwaiter().GetResult();
                        }
                    }
                }
            }

            _signInManager.SignOutAsync().GetAwaiter().GetResult();
            _userManager.DeleteAsync(currentUser).GetAwaiter().GetResult();

            return RedirectToAction("Login", "Account");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CancelAppointment(int appointmentId)
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patientVm = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            var patientId = ResolvePatientEntityId(currentUser, patientVm);

            var appointment = _context.Appointments
                .FirstOrDefault(a => a.AppointmentId == appointmentId && a.PatientId == patientId);

            if (appointment is null)
            {
                TempData["ErrorMessage"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = "Cancelled";
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Appointment cancelled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Book(string scheduleId, string? date)
        {
            var schedule = _context.DoctorSchedule
                .Include(s => s.Doctor).ThenInclude(d => d!.User)
                .FirstOrDefault(s => s.DoctorScheduleId == scheduleId && s.IsAvailable);

            if (schedule?.Doctor is null)
            {
                TempData["ErrorMessage"] = "Selected schedule slot was not found.";
                return RedirectToAction(nameof(Index));
            }

            var dates = UpcomingDates(schedule.DayOfWeek);
            var selected = dates.FirstOrDefault(d => d.ToString("yyyy-MM-dd") == date);
            if (selected == default) selected = dates[0];

            var dayStart = selected.Date;
            var dayEnd = dayStart.AddDays(1);
            var booked = _context.Appointments
                .Where(a => a.DoctorId == schedule.DoctorId &&
                            a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                            a.Status != "Cancelled")
                .Select(a => new { a.StartTime, a.EndTime })
                .ToList();

            var slots = new List<SlotOption>();
            var cur = schedule.StartTime.ToTimeSpan();
            var windowEnd = schedule.EndTime.ToTimeSpan();
            var now = DateTime.Now;

            while (cur + SlotLength <= windowEnd)
            {
                var passed = selected.Date == now.Date && cur <= now.TimeOfDay;
                if (!passed)
                {
                    slots.Add(new SlotOption
                    {
                        Value = cur.ToString(@"hh\:mm"),
                        Label = $"{Fmt(cur)} - {Fmt(cur + SlotLength)}",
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmBooking(string scheduleId, string date, string time)
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patientVm = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            var patientId = ResolvePatientEntityId(currentUser, patientVm);
            if (string.IsNullOrWhiteSpace(patientId))
            {
                TempData["ErrorMessage"] = "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            var schedule = _context.DoctorSchedule
                .FirstOrDefault(s => s.DoctorScheduleId == scheduleId && s.IsAvailable);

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

            if (!UpcomingDates(schedule.DayOfWeek).Contains(day.Date))
            {
                TempData["ErrorMessage"] = "This date is not available for the selected schedule.";
                return RedirectToAction(nameof(Book), new { scheduleId });
            }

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

            var doctorBusy = _context.Appointments.Any(a =>
                a.DoctorId == schedule.DoctorId &&
                a.StartTime < endDateTime && startDateTime < a.EndTime &&
                a.Status != "Cancelled");

            if (doctorBusy)
            {
                TempData["ErrorMessage"] = "Sorry, this time was just booked. Please choose another one.";
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            var patientBusy = _context.Appointments.Any(a =>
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
            _context.SaveChanges();

            TempData["SuccessMessage"] =
                $"Your appointment is booked on {day:dddd, dd MMM yyyy} at {Fmt(t)}.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult MyRecords()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patientVm = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            var patientId = ResolvePatientEntityId(currentUser, patientVm);

            var patient = string.IsNullOrWhiteSpace(patientId)
                ? null
                : _context.Patients.FirstOrDefault(p => p.ID == patientId);

            if (patient is null)
            {
                TempData["ErrorMessage"] = allResult.Item1
                    ? "No patient profile linked to your account was found."
                    : (allResult.Item2 ?? "No patient profile linked to your account was found.");
                return RedirectToAction(nameof(Index));
            }

            var records = _context.Set<MedicalRecord>()
                .Include(r => r.Appointment)
                .Include(r => r.Doctor).ThenInclude(d => d!.User)
                .Include(r => r.Prescriptions)
                    .ThenInclude(p => p.PrescriptionItems)
                        .ThenInclude(i => i.Medication)
                .Where(r => r.Appointment != null && r.Appointment.PatientId == patient.ID)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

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

        public IActionResult MyProfile()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var allResult = patientService.GetAll();
            var patient = allResult.Item3?.FirstOrDefault(p =>
                p.Id == currentUser.Id ||
                (!string.IsNullOrEmpty(currentUser.Email) && p.Email == currentUser.Email));

            if (patient is null)
                return NotFound("No patient profile linked to your account was found.");

            return View(patient);
        }
    }
}