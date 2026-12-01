using Hospital.BLL.ModelVM.Patients;
namespace Hospital.PL.Controllers
{
    public class PatientController : Controller
    {
        private readonly IPatientService ptientService = new PatientService();
        public IActionResult Create()
        {
            return View(new CreatePatientVM());
        }

        public IActionResult SaveCreate(CreatePatientVM PatientVM)
        {
            var result = ptientService.Create(PatientVM);
            if (result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                return View("Create", PatientVM);
            }

            return RedirectToAction("GetAll");
        }

        public IActionResult GetAll()
        {
            var result = ptientService.GetAll();
            return View(result.Item3);
        }

        public IActionResult Edit()
        {
            return View(new EditPatientVM());
        }
        public IActionResult SaveEdit(EditPatientVM PatientVM)
        {
            var result = ptientService.Edit(PatientVM);
            if (!result.Item1)
            {
                ViewBag.MessageError = result.Item2;
                return View("Edit", PatientVM);
            }

            return RedirectToAction("GetAll");
        }

        public IActionResult Delete(string patientID)
        {
            var result = ptientService.Delete(patientID);
            return RedirectToAction("GetAll");
        }
    }
}
