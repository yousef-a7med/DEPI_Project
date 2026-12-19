using Hospital.BLL.ModelVM.Patients;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Patient")]
    public class PatientPortalController : Controller
    {
        private readonly IPatientPortalService _portalService;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        public PatientPortalController(
            IPatientPortalService portalService,
            UserManager<User> userManager,
            SignInManager<User> signInManager)
        {
            _portalService = portalService;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        private string ResolvePatientKey(User? user)
        {
            if (user is null)
                return string.Empty;

            var byId = _portalService.GetProfile(user.Id);
            if (byId.Item1 && byId.Item3 is not null)
                return byId.Item3.Id;

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                var byEmail = _portalService.GetProfile(user.Email);
                if (byEmail.Item1 && byEmail.Item3 is not null)
                    return byEmail.Item3.Id;
            }

            return user.Id;
        }

        public IActionResult Index()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            var key = ResolvePatientKey(currentUser);

            var patient = _portalService.GetProfile(key).Item3;
            var doctors = _portalService.GetDoctors().Item3 ?? new List<Doctor>();
            var myAppointments = _portalService.GetAppointments(key).Item3 ?? new List<Appointment>();

            ViewBag.FullName = patient?.UserName ?? currentUser?.Email ?? User?.Identity?.Name ?? "";
            ViewBag.Email = patient?.Email ?? currentUser?.Email ?? "";
            ViewBag.BloodType = patient?.BloodType.ToString() ?? "";
            ViewBag.Allergies = patient?.Allergies ?? "";
            ViewBag.BirthDate = (patient != null && patient.BirthDate != default) ? patient.BirthDate.ToString("yyyy-MM-dd") : "";
            ViewBag.Gender = patient?.Gender.ToString() ?? "";
            ViewBag.DoctorsCount = doctors.Count;
            ViewBag.OpenSlotsCount = doctors.Sum(d => d.DoctorSchedules?.Count(s => s.IsAvailable) ?? 0);
            ViewBag.MyAppointments = myAppointments;
            ViewBag.BookedDoctorIds = myAppointments
                .Where(a => !string.IsNullOrWhiteSpace(a.DoctorId))
                .Select(a => a.DoctorId!)
                .ToHashSet();

            return View(doctors);
        }

        [HttpGet]
        public IActionResult EditProfile()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var key = ResolvePatientKey(currentUser);
            var res = _portalService.GetProfile(key);
            if (!res.Item1 || res.Item3 is null)
            {
                TempData["ErrorMessage"] = res.Item2 ?? "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            var p = res.Item3;
            var vm = new EditPatientVM
            {
                ID = p.Id,
                UserName = p.UserName,
                Email = p.Email,
                Gender = p.Gender,
                BloodType = p.BloodType,
                BirthDate = p.BirthDate,
                Allergies = p.Allergies
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(
            string FullName, string Email, string BloodType,
            string Allergies, DateTime? BirthDate, string genderValue)
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var key = ResolvePatientKey(currentUser);
            var currentRes = _portalService.GetProfile(key);
            if (!currentRes.Item1 || currentRes.Item3 is null)
            {
                TempData["ErrorMessage"] = currentRes.Item2 ?? "No patient profile linked to your account was found.";
                return RedirectToAction(nameof(Index));
            }

            var current = currentRes.Item3;
            var hasBlood = Enum.TryParse<BloodType>(BloodType, true, out var parsedBlood);
            var hasGender = Enum.TryParse<Gender>(genderValue, true, out var parsedGender);

            var vm = new EditPatientVM
            {
                ID = current.Id,
                UserName = string.IsNullOrWhiteSpace(FullName) ? current.UserName : FullName.Trim(),
                Email = string.IsNullOrWhiteSpace(Email) ? current.Email : Email.Trim(),
                BloodType = hasBlood ? parsedBlood : current.BloodType,
                Allergies = string.IsNullOrWhiteSpace(Allergies) ? (current.Allergies ?? "None") : Allergies.Trim(),
                BirthDate = (BirthDate.HasValue && BirthDate.Value != default) ? BirthDate.Value : current.BirthDate,
                Gender = hasGender ? parsedGender : current.Gender
            };

            var result = _portalService.UpdateProfile(vm);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2;
                return RedirectToAction(nameof(EditProfile));
            }

            if (!string.IsNullOrWhiteSpace(vm.Email) && vm.Email != currentUser.Email)
            {
                var setEmail = _userManager.SetEmailAsync(currentUser, vm.Email).GetAwaiter().GetResult();
                var setUserName = _userManager.SetUserNameAsync(currentUser, vm.Email).GetAwaiter().GetResult();
                if (!setEmail.Succeeded || !setUserName.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ",
                        setEmail.Errors.Concat(setUserName.Errors).Select(e => e.Description));
                    return RedirectToAction(nameof(EditProfile));
                }

                var updateUser = _userManager.UpdateAsync(currentUser).GetAwaiter().GetResult();
                if (!updateUser.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" | ", updateUser.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(EditProfile));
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

            var key = ResolvePatientKey(currentUser);
            var result = _portalService.DeleteProfile(key);
            if (!result.Item1 && result.Item2 != "Patient profile not found.")
            {
                TempData["ErrorMessage"] = result.Item2;
                return RedirectToAction(nameof(Index));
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

            var key = ResolvePatientKey(currentUser);
            var result = _portalService.CancelAppointment(appointmentId, key);
            TempData[result.Item1 ? "SuccessMessage" : "ErrorMessage"] = result.Item2;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Book(string scheduleId, string? date)
        {
            var result = _portalService.GetBookingSlots(scheduleId, date);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Item3);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmBooking(string scheduleId, string date, string time)
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var key = ResolvePatientKey(currentUser);
            var result = _portalService.BookAppointment(key, scheduleId, date, time);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2;
                return RedirectToAction(nameof(Book), new { scheduleId, date });
            }

            TempData["SuccessMessage"] = result.Item2;
            return RedirectToAction(nameof(Index));
        }

        public IActionResult MyRecords()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var key = ResolvePatientKey(currentUser);
            var result = _portalService.GetMedicalHistory(key);
            if (!result.Item1)
            {
                TempData["ErrorMessage"] = result.Item2;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Item3);
        }

        public IActionResult MyProfile()
        {
            var currentUser = _userManager.GetUserAsync(User).GetAwaiter().GetResult();
            if (currentUser is null)
                return RedirectToAction("Login", "Account");

            var key = ResolvePatientKey(currentUser);
            var res = _portalService.GetProfile(key);
            if (!res.Item1 || res.Item3 is null)
                return NotFound("No patient profile linked to your account was found.");

            return View(res.Item3);
        }
    }
}