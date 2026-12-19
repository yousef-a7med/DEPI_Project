using Hospital.BLL.ModelVM.Nurse;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class NurseController : Controller
    {
        private readonly INurseService _nurseService;
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public NurseController(
            INurseService nurseService,
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _nurseService = nurseService;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            if (TempData["MessageError"] is string tempErr)
                ViewBag.MessageError = tempErr;

            var result = _nurseService.GetAll();
            if (!result.Item1)
            {
                if (ViewBag.MessageError == null)
                    ViewBag.MessageError = result.Item2;
                return View(new List<GetAllNurseVM>());
            }

            return View(result.Item3);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateNurseVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCreate(CreateNurseVM nurseVM)
        {
            if (!ModelState.IsValid)
                return View("Create", nurseVM);

            var cleanEmail = nurseVM.Email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(cleanEmail);
            if (existingUser != null)
            {
                ViewBag.MessageError = "This email is already registered.";
                return View("Create", nurseVM);
            }

            var user = new User
            {
                UserName = cleanEmail,
                Email = cleanEmail,
                FullName = nurseVM.FullName.Trim(),
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(user, nurseVM.Password);
            if (!createUserResult.Succeeded)
            {
                ViewBag.MessageError = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
                return View("Create", nurseVM);
            }

            if (!await _roleManager.RoleExistsAsync("Nurse"))
                await _roleManager.CreateAsync(new IdentityRole("Nurse"));

            await _userManager.AddToRoleAsync(user, "Nurse");

            nurseVM.UserID = user.Id;
            var result = _nurseService.Create(nurseVM);
            if (!result.Item1)
            {
                await _userManager.DeleteAsync(user);
                ViewBag.MessageError = result.Item2;
                return View("Create", nurseVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpGet]
        public IActionResult Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction("GetAll");

            var allResult = _nurseService.GetAll();
            var nurse = allResult.Item3?.FirstOrDefault(n => n.NurseId == id);
            if (nurse is null)
                return RedirectToAction("GetAll");

            var vm = new EditNurseVM
            {
                NurseId = nurse.NurseId,
                Shift = nurse.Shift ?? string.Empty,
                Department = nurse.Department ?? string.Empty,
                LicenseNumber = nurse.LicenseNumber ?? string.Empty
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEdit(EditNurseVM nurseVM)
        {
            if (!ModelState.IsValid)
                return View("Edit", nurseVM);

            var result = _nurseService.Edit(nurseVM);
            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                return View("Edit", nurseVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string id)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                var result = _nurseService.Delete(id);
                if (!result.Item1)
                    TempData["MessageError"] = result.Item2;
            }

            return RedirectToAction("GetAll");
        }
    }
}
