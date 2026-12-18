using System.Net;
using Hospital.BLL.ModelVM.AcountVM;
using Hospital.BLL.ModelVM.LoginVM;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.DataBase;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Hospital.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> userManger;
        private readonly SignInManager<User> signInManager;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly HospitalDbContext _context;
        private readonly IEmailService emailService;
        private readonly ILogger<AccountController> logger;

        public AccountController(
            UserManager<User> userManger,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole> roleManager,
            HospitalDbContext context,
            IEmailService emailService,
            ILogger<AccountController> logger)
        {
            this.userManger = userManger;
            this.signInManager = signInManager;
            this.roleManager = roleManager;
            _context = context;
            this.emailService = emailService;
            this.logger = logger;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterUserVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email?.Trim();
            var userName = model.UserName?.Trim();
            var fullName = model.FullName?.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("Email", "Email is required.");
                return View(model);
            }

            var roleToAssign = model.Role == default ? Role.Patient : model.Role;
            if (roleToAssign != Role.Patient && roleToAssign != Role.Doctor && roleToAssign != Role.Nurse)
            {
                ModelState.AddModelError("", "Invalid role selected.");
                return View(model);
            }

            if (roleToAssign == Role.Doctor &&
                (string.IsNullOrWhiteSpace(model.Specialization) ||
                 string.IsNullOrWhiteSpace(model.LicenseNumber) ||
                 model.Price == null))
            {
                ModelState.AddModelError("", "Doctor data (specialization, license, price) is required.");
                return View(model);
            }

            var user = new User
            {
                UserName = userName,
                Email = email,
                FullName = fullName,
                Role = roleToAssign
            };

            var result = await userManger.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var selectedRole = roleToAssign.ToString();

                if (!await roleManager.RoleExistsAsync(selectedRole))
                {
                    await roleManager.CreateAsync(new IdentityRole(selectedRole));
                }

                if (!await userManger.IsInRoleAsync(user, selectedRole))
                {
                    await userManger.AddToRoleAsync(user, selectedRole);
                }

                if (roleToAssign == Role.Doctor)
                {
                    try
                    {
                        var doctor = new Doctor(
                            model.LicenseNumber!.Trim(),
                            model.Specialization!.Trim(),
                            model.Price!.Value)
                        {
                            DoctorId = Guid.NewGuid().ToString(),
                            UserID = user.Id
                        };

                        _context.Doctors.Add(doctor);
                        await _context.SaveChangesAsync();
                    }
                    catch
                    {
                        await userManger.DeleteAsync(user);
                        ModelState.AddModelError("", "Could not create the doctor profile. Please try again.");
                        return View(model);
                    }
                }
                else if (roleToAssign == Role.Patient)
                {
                    var existingPatient = _context.Patients.FirstOrDefault(p => p.UserID == user.Id || p.Email == email);
                    if (existingPatient == null)
                    {
                        var birthDateValue = (model.BirthDate.HasValue && model.BirthDate.Value != default)
                            ? model.BirthDate.Value
                            : new DateTime(2000, 1, 1);

                        var patient = new Patient
                        {
                            ID = Guid.NewGuid().ToString(),
                            UserID = user.Id,
                            Email = email,
                            UserName = userName,
                            Allergies = string.IsNullOrWhiteSpace(model.Allergies) ? "None" : model.Allergies.Trim(),
                            BirthDate = birthDateValue,
                            Gender = model.Gender ?? default,
                            BloodType = model.BloodType ?? default
                        };

                        _context.Patients.Add(patient);
                        await _context.SaveChangesAsync();
                    }
                }
                else if (roleToAssign == Role.Nurse)
                {
                    try
                    {
                        var nurse = new Nurse
                        {
                            NurseId = Guid.NewGuid().ToString(),
                            UserID = user.Id,
                            Shift = model.Shift?.Trim(),
                            Department = model.Department?.Trim(),
                            LicenseNumber = model.NurseLicenseNumber?.Trim(),
                            MedicalRecords = new List<MedicalRecord>(),
                            Appointments = new List<Appointment>()
                        };

                        _context.Nurses.Add(nurse);
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        await userManger.DeleteAsync(user);
                        var realError = ex.InnerException?.Message ?? ex.Message;
                        ModelState.AddModelError("", $"Could not create the nurse profile: {realError}");
                        return View(model);
                    }
                }

                var verificationEmailSent = false;
                try
                {
                    await SendVerificationEmailAsync(user);
                    verificationEmailSent = true;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Verification email failed for {Email}", email);
                    verificationEmailSent = false;
                }

                ViewBag.Email = email;
                ViewBag.EmailSent = verificationEmailSent;
                return View("RegistrationComplete");
            }

            foreach (var item in result.Errors)
            {
                ModelState.AddModelError("", item.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVm model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var loginInput = (model.Email ?? model.UserName)?.Trim();

            if (!string.IsNullOrWhiteSpace(loginInput))
            {
                var user = loginInput.Contains("@")
                    ? await userManger.FindByEmailAsync(loginInput)
                    : await userManger.FindByNameAsync(loginInput);

                if (user != null && !string.IsNullOrWhiteSpace(user.UserName))
                {
                    if (await userManger.CheckPasswordAsync(user, model.Password))
                    {
                        var isPersistent = Request.Form["remember"].Count > 0;

                        var roles = await userManger.GetRolesAsync(user);
                        bool isAdmin = roles.Contains("Admin") || user.Role == Role.Admin;

                        await signInManager.SignInAsync(user, isPersistent);

                        if (isAdmin)
                        {
                            return Redirect("/DashBoard/Index");
                        }

                        if (roles.Contains("Doctor"))
                        {
                            return Redirect("/DoctorPortal/Index");
                        }

                        if (roles.Contains("Nurse"))
                        {
                            return Redirect("/NurseDashboard/Index");
                        }

                        return Redirect("/PatientPortal/Index");
                    }
                }
            }

            ModelState.AddModelError("", "Invalid Email/UserName Or Password");
            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var user = await userManger.FindByEmailAsync(email);

            if (user != null && !string.IsNullOrWhiteSpace(user.Email))
            {
                try
                {
                    await SendPasswordResetEmailAsync(user);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Password reset email failed for {Email}", email);
                    ModelState.AddModelError("", "Could not send the reset email. Try again later.");
                    return View(model);
                }
            }

            return View("ForgotPasswordConfirmation", email);
        }

        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            var model = new ResetPasswordVM
            {
                Email = email ?? string.Empty,
                Token = token ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "Invalid password reset link.");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManger.FindByEmailAsync(model.Email.Trim());
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid password reset link.");
                return View(model);
            }

            var result = await userManger.ResetPasswordAsync(user, model.Token, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            return View("ResetPasswordConfirmation");
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                return View(false);
            }

            var user = await userManger.FindByIdAsync(userId);
            if (user == null)
            {
                return View(false);
            }

            var result = await userManger.ConfirmEmailAsync(user, token);
            return View(result.Succeeded);
        }

        public async Task<IActionResult> signout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        private async Task SendVerificationEmailAsync(User user)
        {
            var token = await userManger.GenerateEmailConfirmationTokenAsync(user);
            var callback = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, token }, Request.Scheme);
            if (string.IsNullOrWhiteSpace(callback))
            {
                throw new InvalidOperationException("Could not build the verification link.");
            }

            var name = WebUtility.HtmlEncode(user.FullName ?? user.UserName ?? "there");
            var link = WebUtility.HtmlEncode(callback);
            var body = $"<p>Hello {name}</p>" +
                       "<p>Verify your email address to complete your registration.</p>" +
                       $"<p><a href=\"{link}\">Verify email</a></p>";

            await emailService.SendAsync(user.Email!, "Verify your email", body);
        }

        private async Task SendPasswordResetEmailAsync(User user)
        {
            var token = await userManger.GeneratePasswordResetTokenAsync(user);
            var callback = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, Request.Scheme);
            if (string.IsNullOrWhiteSpace(callback))
            {
                throw new InvalidOperationException("Could not build the password reset link.");
            }

            var name = WebUtility.HtmlEncode(user.FullName ?? user.UserName ?? "there");
            var link = WebUtility.HtmlEncode(callback);
            var body = $"<p>Hello {name}</p>" +
                       "<p>Use the link below to reset your password. The link expires soon.</p>" +
                       $"<p><a href=\"{link}\">Reset password</a></p>";

            await emailService.SendAsync(user.Email!, "Reset your password", body);
        }
    }
}