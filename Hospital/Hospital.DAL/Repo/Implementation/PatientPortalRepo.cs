using System.Linq.Expressions;
using Hospital.DAL.DataBase;
using Hospital.DAL.Entities;
using Hospital.DAL.Repo.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace Hospital.DAL.Repo.Implementation
{
    public class PatientPortalRepo : IPatientPortalRepo
    {
        private readonly HospitalDbContext _context;

        public PatientPortalRepo(HospitalDbContext context)
        {
            _context = context;
        }

        public (bool, string?, Patient?) GetPatientByFilter(Expression<Func<Patient, bool>> filter)
        {
            try
            {
                return (true, null, _context.Patients.FirstOrDefault(filter));
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, List<Doctor>?) GetDoctorsWithSchedules(Expression<Func<Doctor, bool>>? filter = null)
        {
            try
            {
                IQueryable<Doctor> query = _context.Doctors
                    .Include(d => d.User)
                    .Include(d => d.DoctorSchedules);

                if (filter != null)
                    query = query.Where(filter);

                return (true, null, query.ToList());
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, List<Appointment>?) GetAppointments(Expression<Func<Appointment, bool>> filter)
        {
            try
            {
                var list = _context.Appointments
                    .Include(a => a.Doctor).ThenInclude(d => d!.User)
                    .Where(filter)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ThenByDescending(a => a.StartTime)
                    .ToList();

                return (true, null, list);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, Appointment?) GetAppointmentByFilter(Expression<Func<Appointment, bool>> filter)
        {
            try
            {
                return (true, null, _context.Appointments.FirstOrDefault(filter));
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?) AddAppointment(Appointment appointment)
        {
            try
            {
                _context.Appointments.Add(appointment);
                _context.SaveChanges();
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool, string?) UpdateAppointmentStatus(int appointmentId, string status)
        {
            try
            {
                var appt = _context.Appointments.FirstOrDefault(a => a.AppointmentId == appointmentId);
                if (appt is null)
                    return (false, "Appointment not found.");

                appt.Status = status;
                _context.SaveChanges();
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool, string?, DoctorSchedule?) GetScheduleByFilter(Expression<Func<DoctorSchedule, bool>> filter)
        {
            try
            {
                return (true, null, _context.DoctorSchedule
                    .Include(s => s.Doctor).ThenInclude(d => d!.User)
                    .FirstOrDefault(filter));
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, List<MedicalRecord>?) GetMedicalRecords(Expression<Func<MedicalRecord, bool>> filter)
        {
            try
            {
                var records = _context.Set<MedicalRecord>()
                    .Include(r => r.Appointment)
                    .Include(r => r.Doctor).ThenInclude(d => d!.User)
                    .Include(r => r.Prescriptions)
                        .ThenInclude(p => p.PrescriptionItems)
                            .ThenInclude(i => i.Medication)
                    .Where(filter)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToList();

                return (true, null, records);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }
    }
}