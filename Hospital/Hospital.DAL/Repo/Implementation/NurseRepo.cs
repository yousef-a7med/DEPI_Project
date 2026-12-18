using Microsoft.EntityFrameworkCore;

namespace Hospital.DAL.Repo.Implementation
{
    public class NurseRepo : INurseRepo
    {
        private readonly HospitalDbContext Db;
        public NurseRepo(HospitalDbContext Db)
        {
            this.Db = Db;
        }

        public (bool, string?) Create(Nurse nurse)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(nurse.NurseId))
                    nurse.NurseId = Guid.NewGuid().ToString();

                var result = Db.Nurses.Add(nurse);
                Db.SaveChanges();
                if (string.IsNullOrEmpty(result.Entity.NurseId))
                    return (true, "Nurse not added in DB :(");

                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message);
            }
        }

        public (bool, string?) Edit(Nurse newNurse, string oldNurseId)
        {
            try
            {
                var oldNurse = Db.Nurses.Where(a => a.NurseId == oldNurseId).FirstOrDefault();
                if (oldNurse == null)
                    return (true, "There is no Nurse in Db :(");

                oldNurse.Shift = newNurse.Shift;
                oldNurse.Department = newNurse.Department;
                oldNurse.LicenseNumber = newNurse.LicenseNumber;

                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message);
            }
        }

        public (bool, string?, List<Nurse>?) GetAll(Expression<Func<Nurse, bool>>? filter)
        {
            try
            {
                var result = Db.Nurses.Include(n => n.User).Where(filter).ToList();

                if (result.Count > 0)
                    return (false, null, result);

                return (true, "There is no Data :(", null);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message, null);
            }
        }

        public (bool, string?, Nurse?) GetById(string nurseId)
        {
            try
            {
                var nurse = Db.Nurses.Where(a => a.NurseId == nurseId).FirstOrDefault();
                if (nurse == null)
                    return (true, "There is no Nurse in Db :(", null);

                return (false, null, nurse);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message, null);
            }
        }

        public (bool, string?) Delete(string nurseId)
        {
            try
            {
                var nurse = Db.Nurses.Where(a => a.NurseId == nurseId).FirstOrDefault();
                if (nurse == null)
                    return (true, "There is no Nurse in Db :(");            
                var appts = Db.Appointments.Where(a => a.NurseId == nurseId).ToList();
                foreach (var a in appts)
                    a.NurseId = null;

                var records = Db.MedicalRecords.Where(m => m.NurseId == nurseId).ToList();
                foreach (var m in records)
                    m.NurseId = null;

                Db.Nurses.Remove(nurse);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message);
            }
        }
    }
}
