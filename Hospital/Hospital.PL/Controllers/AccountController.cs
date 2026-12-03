using Hospital.BLL.ModelVM.AcountVM;
using Hospital.BLL.ModelVM.LoginVM;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> userManger;
        private readonly SignInManager<User> signInManager;
        private readonly RoleManager<IdentityRole> roleManager;

        public AccountController(
            UserManager<User> userManger,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            this.userManger = userManger;
            this.signInManager = signInManager;
            this.roleManager = roleManager;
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

            var user = new User
            {
                UserName = userName,
                Email = email,
                FullName = fullName,
                Role = model.Role
            };

            var result = await userManger.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var selectedRole = model.Role.ToString();

                if (!await roleManager.RoleExistsAsync(selectedRole))
                {
                    await roleManager.CreateAsync(new IdentityRole(selectedRole));
                }

                var isHaveRole = await userManger.IsInRoleAsync(user, selectedRole);
                if (!isHaveRole)
                {
                    await userManger.AddToRoleAsync(user, selectedRole);
                }

                return RedirectToAction("Login");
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
                    var result = await signInManager.PasswordSignInAsync(user.UserName, model.Password, true, false);

                    if (result.Succeeded)
                    {
                        if (await userManger.IsInRoleAsync(user, "Admin"))
                        {
                            return RedirectToAction("DashBoard", "DashBoard");
                        }

                        return RedirectToAction("Index", "Home");
                    }
                }
            }

            ModelState.AddModelError("", "Invalid Email/UserName Or Password");
            return View(model);
        }

        public async Task<IActionResult> signout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}