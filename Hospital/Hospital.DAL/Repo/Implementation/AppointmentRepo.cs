
using Microsoft.EntityFrameworkCore;

namespace Hospital.DAL.Repo.Implementation
{
    public class AppointmentRepo : IAppointmentRepo
    {
        private readonly HospitalDbContext Db;
        public AppointmentRepo(HospitalDbContext Db)
        {
            this.Db = Db;
        }

        (bool, string?) IAppointmentRepo.Create(Appointment appointment)
        {
            try
            {
                var result = Db.Appointments.Add(appointment);
                Db.SaveChanges();


                if (result.Entity.AppointmentId == 0)
                    return (true, "Appointment Not Added in DB");

                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        (bool, string?) IAppointmentRepo.Delete(int appointmentID)
        {
            try
            {
                var appointment = Db.Appointments.FirstOrDefault(p => p.AppointmentId == appointmentID);


                if (appointment == null)
                    return (true, "Appointment is not Found in DB");

                var records = Db.MedicalRecords.Where(m => m.AppointmentId == appointmentID).ToList();
                if (records.Count > 0)
                {
                    var recordIds = records.Select(m => m.MedicalRecordId).ToList();
                    var prescriptions = Db.Prescriptions.Where(p => p.MedicalRecordId != null && recordIds.Contains(p.MedicalRecordId.Value)).ToList();
                    if (prescriptions.Count > 0)
                    {
                        var prescriptionIds = prescriptions.Select(p => p.PrescriptionId).ToList();
                        var items = Db.PrescriptionItems.Where(i => i.PrescriptionId != null && prescriptionIds.Contains(i.PrescriptionId.Value)).ToList();
                        if (items.Count > 0)
                            Db.PrescriptionItems.RemoveRange(items);

                        Db.Prescriptions.RemoveRange(prescriptions);
                    }

                    Db.MedicalRecords.RemoveRange(records);
                }

                Db.Appointments.Remove(appointment);
                Db.SaveChanges();

                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.InnerException?.Message ?? ex.Message);
            }
        }

        (bool, string?) IAppointmentRepo.Edit(Appointment newAppointment, int oldAppointmentID)
        {
            try
            {
                var oldAppointment = Db.Appointments.Where(a => a.AppointmentId == oldAppointmentID).FirstOrDefault();


                if (oldAppointment == null)
                    return (true, "There is no appointment in DB");


                oldAppointment.AppointmentDate = newAppointment.AppointmentDate;
                oldAppointment.StartTime = newAppointment.StartTime;
                oldAppointment.EndTime = newAppointment.EndTime;
                oldAppointment.Status = newAppointment.Status;
                oldAppointment.Notes = newAppointment.Notes;
                oldAppointment.DoctorId = newAppointment.DoctorId;
                oldAppointment.PatientId = newAppointment.PatientId;
                oldAppointment.NurseId = newAppointment.NurseId;

                Db.SaveChanges();

                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        (bool, string?, List<Appointment>?) IAppointmentRepo.GetAll(Expression<Func<Appointment, bool>> filter)
        {
            try
            {
                var result = Db.Appointments
                    .Include(a => a.Patient).ThenInclude(p => p!.User)
                    .Include(a => a.Doctor).ThenInclude(d => d!.User)
                    .Where(filter)
                    .ToList();
                if (result.Count > 0)
                    return (false, null, result);
                return (true, "There is no Data", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }


        (bool, string?, Appointment?) IAppointmentRepo.GetByFilter(Expression<Func<Appointment, bool>> filter)
        {
            try
            {
                var result = Db.Appointments.FirstOrDefault(filter);
                if (result != null)
                    return (false, null, result);
                return (true, "There is no Data", null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }


        (bool, string?, Appointment?) IAppointmentRepo.GetById(int appointmentId)
        {
            try
            {
                var appointment = Db.Appointments.FirstOrDefault(u => u.AppointmentId == appointmentId);
                if (appointment == null)
                    return (true, "Appointment is not Found in DB", null);

                return (false, null, appointment);
            }
            catch (Exception ex)
            {
                return (true, ex.Message, null);
            }
        }
    }
}