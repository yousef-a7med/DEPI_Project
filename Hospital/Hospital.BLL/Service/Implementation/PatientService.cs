namespace Hospital.BLL.Service.Implementation
{
    public class PatientService : IPatientService
    {
        private IPatientRepo patientRepo;
        public PatientService(IPatientRepo patientRepo)
        {
                this.patientRepo=patientRepo;
        }
        (bool, string? ) IPatientService.Create(CreatePatientVM createpatientVM)
        {
            try
            {
                if (createpatientVM is null)
                    return (false, "Invalid patient data");

                var checkEmail = patientRepo.GetByFilter(u => u.Email.ToLower() == createpatientVM.Email.ToLower());
                if (checkEmail.Item1)
                    return (false, "Email already exists");

                if (!Enum.IsDefined(typeof(Gender), createpatientVM.Gender))
                    return (false, "Invalid gender");

                if (!Enum.IsDefined(typeof(BloodType), createpatientVM.BloodType))
                    return (false, "Invalid blood type");

                if (createpatientVM.BirthDate == default || createpatientVM.BirthDate > DateTime.Now)
                    return (false, "Invalid birth date");

                if (string.IsNullOrWhiteSpace(createpatientVM.Allergies))
                    return (false, "Allergies are required");

                var newPatient = new Patient
                {
                    Gender = createpatientVM.Gender,
                    UserName = createpatientVM.UserName,
                    Email = createpatientVM.Email,
                    BloodType = createpatientVM.BloodType,
                    BirthDate = createpatientVM.BirthDate,
                    Allergies = createpatientVM.Allergies
                };

                patientRepo.Create(newPatient);
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
        

        (bool, string?, PatientVM? ) IPatientService.Delete(string PatientID)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PatientID))
                    return (false, "Invalid patient ID", null);

                var result = patientRepo.GetByFilter(p => p.ID == PatientID);

                var deletedUserVm = new PatientVM
                {
                    Gender = result.Item3.Gender,
                    UserName= result.Item3.UserName,
                    Email = result.Item3.Email,
                    BloodType = result.Item3.BloodType,
                    BirthDate = result.Item3.BirthDate,
                    Allergies = result.Item3.Allergies
                };

                patientRepo.Delete(PatientID);
                return (true, null, deletedUserVm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        (bool, string?, EditPatientVM) IPatientService.Edit(EditPatientVM editpatientVM)
        {
            try
            {
                if (editpatientVM is null)
                    return (false, "Invalid patient data", null);

                if (string.IsNullOrWhiteSpace(editpatientVM.Email))
                    return (false, " email is required", null);

                if (string.IsNullOrWhiteSpace(editpatientVM.ID))
                    return (false, "Invalid patient ID", null);

                if (!Enum.IsDefined(typeof(Gender), editpatientVM.Gender))
                    return (false, "Invalid gender", null);

                if (!Enum.IsDefined(typeof(BloodType), editpatientVM.BloodType))
                    return (false, "Invalid blood type", null);

                if (editpatientVM.BirthDate == default || editpatientVM.BirthDate > DateTime.Now)
                    return (false, "Invalid birth date", null);

                if (string.IsNullOrWhiteSpace(editpatientVM.Allergies))
                    return (false, "Allergies are required", null);

                var oldPatient = patientRepo.GetByFilter(p => p.ID == editpatientVM.ID);

                var newEditPatient = new Patient
                {
                    Gender = editpatientVM.Gender,
                    UserName = editpatientVM.UserName,
                    Email = editpatientVM.Email,
                    BloodType = editpatientVM.BloodType,
                    BirthDate = editpatientVM.BirthDate,
                    Allergies = editpatientVM.Allergies
                };

                patientRepo.Edit(newEditPatient, oldPatient.Item3.ID);
                return (true, null, editpatientVM);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        (bool, string?, List<GetAllPatientVM>) IPatientService.GetAll()
        {
            try
            {
                var result = patientRepo.GetAll(p => true);

                if (result.Item1)
                    return (false, result.Item2 ?? "No patients found", new List<GetAllPatientVM>());

                var getAllPatientVm = result.Item3?
                    .Select(p => new GetAllPatientVM
                    {
                        Id = p.ID,
                        UserName= p.UserName,
                        Email = p.Email,
                        Gender = p.Gender,
                        BirthDate = p.BirthDate,
                        BloodType = p.BloodType,
                        Allergies = p.Allergies
                    })
                    .ToList() ?? new List<GetAllPatientVM>();

                return (true, null, getAllPatientVm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new List<GetAllPatientVM>());
            }
        }

        (bool, string?, PatientVM) IPatientService.Save(PatientVM patientVM)
        {
            try
            {
                if (patientVM is null)
                    return (false, "Invalid patient data", new PatientVM());

                if ( string.IsNullOrWhiteSpace(patientVM.Email))
                    return (false, " email is required", new PatientVM());

                if (!Enum.IsDefined(typeof(Gender), patientVM.Gender))
                    return (false, "Invalid gender", new PatientVM());

                if (!Enum.IsDefined(typeof(BloodType), patientVM.BloodType))
                    return (false, "Invalid blood type", new PatientVM());

                var existingPatient = patientRepo.GetByFilter(p => p.ID == patientVM.ID);

                if (existingPatient.Item3 is not null)
                {
                    var updatedPatient = new Patient
                    {
                        Gender = patientVM.Gender,
                        UserName = patientVM.UserName,
                        Email = patientVM.Email,
                        BloodType = patientVM.BloodType,
                        BirthDate = patientVM.BirthDate,
                        Allergies = patientVM.Allergies
                    };

                    patientRepo.Edit(updatedPatient, existingPatient.Item3.ID);
                }
                else
                {
                    var newPatient = new Patient
                    {
                        Gender = patientVM.Gender,
                        UserName= patientVM.UserName,
                        Email= patientVM.Email,
                        BloodType = patientVM.BloodType,
                        BirthDate = patientVM.BirthDate,
                        Allergies = patientVM.Allergies
                    };

                    patientRepo.Create(newPatient);
                }

                return (true, null, patientVM);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new PatientVM());
            }
        }
    }
}
