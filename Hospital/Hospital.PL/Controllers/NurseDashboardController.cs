using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    [Authorize(Roles = "Nurse")]
    public class NurseDashboardController : Controller
    {
        private readonly INurseService _nurseService;
        private readonly IPrescriptionService _prescriptionService;
        private readonly UserManager<User> _userManager;

        public NurseDashboardController(
            INurseService nurseService,
            IPrescriptionService prescriptionService,
            UserManager<User> userManager)
        {
            _nurseService = nurseService;
            _prescriptionService = prescriptionService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewData["Title"] = "Nurse Dashboard";
            ViewData["Page"] = "nurse-dashboard";
            ViewData["FullName"] = !string.IsNullOrWhiteSpace(user?.FullName)
                ? user.FullName
                : (user?.UserName ?? User.Identity?.Name ?? "Nurse");

            var nursesResult = _nurseService.GetAll();
            var prescriptionsResult = _prescriptionService.GetAll();

            ViewData["TotalNurses"] = nursesResult.Item3?.Count ?? 0;
            ViewData["TotalPrescriptions"] = prescriptionsResult.Item3?.Count ?? 0;

            return View();
        }
    }
}