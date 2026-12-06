using Hospital.BLL.ModelVM.Prescription;
using Hospital.BLL.Service.Abstraction;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.PL.Controllers
{
    public class PrescriptionItemsController : Controller
    {
        private readonly IPrescriptionService _prescriptionService;

        public PrescriptionItemsController(IPrescriptionService prescriptionService)
        {
            _prescriptionService = prescriptionService;
        }

        [HttpGet]
        public IActionResult Index(int prescriptionId)
        {
            if (prescriptionId <= 0)
                return RedirectToAction("GetAll", "Prescription");

            var allResult = _prescriptionService.GetAll();
            var prescription = allResult.Item3?.FirstOrDefault(p => p.PrescriptionId == prescriptionId);
            if (prescription is null)
                return RedirectToAction("GetAll", "Prescription");

            if (TempData["MessageError"] is string errorMsg)
                ViewBag.MessageError = errorMsg;

            ViewBag.PrescriptionId = prescriptionId;
            return View(prescription);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int prescriptionId, string status)
        {
            if (prescriptionId <= 0)
                return RedirectToAction("GetAll", "Prescription");

            var allResult = _prescriptionService.GetAll();
            var prescription = allResult.Item3?.FirstOrDefault(p => p.PrescriptionId == prescriptionId);
            if (prescription is null)
                return RedirectToAction("GetAll", "Prescription");

            var vm = new EditPrescriptionVM
            {
                PrescriptionId = prescription.PrescriptionId,
                IssuedDate = prescription.IssuedDate,
                Status = status,
                Instructions = prescription.Instructions,
                PatientId = prescription.PatientId
            };

            var result = _prescriptionService.Edit(vm);
            if (!result.Item1)
                TempData["MessageError"] = result.Item2;

            return RedirectToAction("Index", new { prescriptionId });
        }
    }
}