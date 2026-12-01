namespace Hospital.DAL.Repo.Implementation
{
    public class PatientRepo : IPatientRepo
    {
        private readonly HospitalDbContext Db;
        public PatientRepo(HospitalDbContext Db)
        {
                this.Db = Db;
        }


        public (bool, string?,Patient?) GetByFilter(Expression<Func<Patient, bool>> filter)
        {
            try
            {
                var result = Db.Patients.Where(filter).FirstOrDefault();
                if (result != null)
                    return (false, null, result);
                return (true, "There is no Data", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        (bool, string?) IPatientRepo.Create(Patient patient)
        {
            try
            {
                var result = Db.Patients.Add(patient);
                Db.SaveChanges();
                if (string.IsNullOrEmpty(result.Entity.ID))
                    return (true, "Patient Not Added in DB");
                return (false, null);

            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        (bool, string?) IPatientRepo.Delete(string PatientID)
        {
            try
            {
                var patient = Db.Patients.FirstOrDefault(p => p.ID == PatientID);
                if (patient is null)
                    return (true, "User is not Found in DB");

                Db.Patients.Remove(patient);
                Db.SaveChanges();

                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        (bool, string?) IPatientRepo.Edit(Patient newPatient, string oldPatientID)
        {
            try
            {
                var oldPatient = Db.Patients.Where(a => a.ID == oldPatientID).FirstOrDefault();
                if (oldPatient is null)
                    return (true, "There is no patient in DB");

                oldPatient.UserName = newPatient.UserName;
                oldPatient.Email = newPatient.Email;
                oldPatient.BirthDate = newPatient.BirthDate;
                oldPatient.BloodType = newPatient.BloodType;
                oldPatient.Allergies = newPatient.Allergies;
                oldPatient.Gender = newPatient.Gender;
                Db.SaveChanges();

                return (true, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        (bool, string?, List<Patient>?) IPatientRepo.GetAll(Expression<Func<Patient, bool>> filter)
        {
            try
            {
                var result = Db.Patients.Where(filter).ToList();
                if (result.Count > 0)
                    return (false, null, result);
                return (true, "There is no Data", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }

        

        (bool, string?, Patient?) IPatientRepo.GetByID(string PatientID)
        {
            try
            {
                var patient = Db.Patients.FirstOrDefault(u => u.ID == PatientID);
                if (patient.ID == null)
                    return (true, "patient is not Found in DB", null);

                return (false, null, patient);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }
    }
}
