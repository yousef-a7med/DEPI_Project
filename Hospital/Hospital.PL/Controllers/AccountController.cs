using Hospital.BLL.ModelVM.AcountVM;
using Hospital.BLL.ModelVM.LoginVM;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> userManger;
        private readonly SignInManager<User> signInManager;

        public AccountController(UserManager<User> userManger, SignInManager<User> signInManager)
        {
            this.userManger = userManger;
            this.signInManager = signInManager;
        }


        [HttpGet]
        public async Task<IActionResult> Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register(RegisterUserVM model)
        { //Save in DB

            var user = new User()
            {

                UserName = model.Email,
                Email = model.Email
            };

            var result = await userManger.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var IsHaveRole = await userManger.IsInRoleAsync(user, "Admin");
                if (!IsHaveRole)
                {


                    var resultrole = await userManger.AddToRoleAsync(user, "Admin");
                }


                return RedirectToAction("Login");
            }

            else
            {

                foreach (var item in result.Errors)

                    ModelState.AddModelError("Password", item.Description);

            }
            return View(model);

        }
        [HttpGet]
        public async Task<IActionResult> Login()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(LoginVm model)
        {
            var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, true, false);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }
            else
            {

                ModelState.AddModelError("", "Invalid UserName Or Password");

            }


            return View();
        }


        public async Task<IActionResult> signout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login");


        }
        //public IActionResult Index()
        //{
        //    return View();
        //}
    }
}

