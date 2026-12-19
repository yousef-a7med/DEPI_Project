using Hospital.BLL.ModelVM.Doctor;
using Hospital.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class DoctorController : Controller
    {
        private readonly IDoctorService doctorService;
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DoctorController(
            IDoctorService doctorService,
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            this.doctorService = doctorService;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public IActionResult GetAll()
        {
            var result = doctorService.GetAll();
            if (!result.Item1)
                ViewBag.MessageError = result.Item2;

            return View(result.Item3 ?? new List<GetAllVM>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreatDoctorVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCreate(CreatDoctorVM creatDoctorVM)
        {
            if (!ModelState.IsValid)
                return View("Create", creatDoctorVM);

            var cleanEmail = creatDoctorVM.Email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(cleanEmail);
            if (existingUser != null)
            {
                ViewBag.MessageError = "This email is already registered.";
                return View("Create", creatDoctorVM);
            }

            var user = new User
            {
                UserName = cleanEmail,
                Email = cleanEmail,
                FullName = creatDoctorVM.FullName.Trim(),
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(user, creatDoctorVM.Password);
            if (!createUserResult.Succeeded)
            {
                ViewBag.MessageError = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
                return View("Create", creatDoctorVM);
            }

            if (!await _roleManager.RoleExistsAsync("Doctor"))
                await _roleManager.CreateAsync(new IdentityRole("Doctor"));

            await _userManager.AddToRoleAsync(user, "Doctor");

            creatDoctorVM.UserID = user.Id;
            var result = doctorService.Creat(creatDoctorVM);
            if (!result.Item1)
            {
                await _userManager.DeleteAsync(user);
                ViewBag.MessageError = result.Item2;
                return View("Create", creatDoctorVM);
            }

            return RedirectToAction("GetAll");
        }

        public IActionResult Edit(string DoctorId)
        {
            if (string.IsNullOrWhiteSpace(DoctorId))
                return RedirectToAction("GetAll");

            var allResult = doctorService.GetAll();
            var doctor = allResult.Item3?.FirstOrDefault(p => p.DoctorId == DoctorId);
            if (doctor is null)
                return RedirectToAction("GetAll");

            var vm = new EditDoctorVM
            {
                DoctorId = doctor.DoctorId,
                Specialization = doctor.Specialization,
                LicenseNumber = doctor.LicenseNumber,
                Price = doctor.Price,
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveEdit(EditDoctorVM editDoctorVM)
        {
            if (!ModelState.IsValid)
                return View("Edit", editDoctorVM);

            var result = doctorService.Edit(editDoctorVM);
            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                return View("Edit", editDoctorVM);
            }

            return RedirectToAction("GetAll");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string DoctorId)
        {
            var result = doctorService.Delete(DoctorId);
            if (!result.Item1)
                TempData["MessageError"] = result.Item2;

            return RedirectToAction("GetAll");
        }
    }
}
