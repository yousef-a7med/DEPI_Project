using Hospital.DAL.DataBase;
using Hospital.DAL.Enum;
using Hospital.PL.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
                return NotFound("No doctor profile linked to your account was found:(");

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

            var patientIds = todayList.Concat(upcomingList).Select(a => a.PatientId).Distinct().ToList();
            var patientNames = await _context.Patients
                .Where(p => patientIds.Contains(p.ID))
                .ToDictionaryAsync(p => p.ID, p => p.UserName ?? "Patient");

            AppointmentRow ToRow(Appointment a) => new()
            {
                Id = a.AppointmentId,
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
                Schedule = doctor.DoctorSchedules
                    .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime)
                    .Select(s => new ScheduleRow
                    {
                        Id = s.DoctorScheduleId,
                        Day = s.DayOfWeek.ToString(),
                        Time = $"{s.StartTime:hh\\:mm} - {s.EndTime:hh\\:mm}",
                        IsAvailable = s.IsAvailable == IsActive.Active
                    }).ToList()
            };

            return View(vm);
        }

      
        private async Task<Doctor?> GetCurrentDoctorAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Doctors.FirstOrDefaultAsync(d => d.UserID == userId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSlot(DaysOfWeek day, TimeOnly start, TimeOnly end)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found.");

            if (end <= start)
            {
                TempData["ErrorMessage"] = "End time must be after start time";
                return RedirectToAction(nameof(Index));
            }

            var overlap = await _context.DoctorSchedule.AnyAsync(s =>
                s.DoctorId == doctor.DoctorId &&
                s.DayOfWeek == day &&
                s.StartTime < end &&
                start < s.EndTime);

            if (overlap)
            {
                TempData["ErrorMessage"] = "This slot overlaps with an existing slot";
                return RedirectToAction(nameof(Index));
            }

            var slot = new DoctorSchedule(day, start, end)
            {
                DoctorScheduleId = Guid.NewGuid().ToString(),
                DoctorId = doctor.DoctorId,
                IsAvailable = IsActive.Active
            };
            _context.DoctorSchedule.Add(slot);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Slot added";
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSlot(string id)
        {
            var doctor = await GetCurrentDoctorAsync();
            if (doctor is null)
                return NotFound("No doctor profile linked to your account was found:(");

            var slot = await _context.DoctorSchedule
                .FirstOrDefaultAsync(s => s.DoctorScheduleId == id && s.DoctorId == doctor.DoctorId);

            if (slot is null)
            {
                TempData["ErrorMessage"] = "Slot not found";
                return RedirectToAction(nameof(Index));
            }

            _context.DoctorSchedule.Remove(slot);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Slot deleted";
            return RedirectToAction(nameof(Index));
        }
    }
}