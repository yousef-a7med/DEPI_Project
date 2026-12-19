using System.Linq.Expressions;
using Hospital.DAL.Entities;

namespace Hospital.DAL.Repo.Abstraction
{
    public interface IPatientPortalRepo
    {
        (bool, string?, Patient?) GetPatientByFilter(Expression<Func<Patient, bool>> filter);
        (bool, string?, List<Doctor>?) GetDoctorsWithSchedules(Expression<Func<Doctor, bool>>? filter = null);
        (bool, string?, List<Appointment>?) GetAppointments(Expression<Func<Appointment, bool>> filter);
        (bool, string?, Appointment?) GetAppointmentByFilter(Expression<Func<Appointment, bool>> filter);
        (bool, string?) AddAppointment(Appointment appointment);
        (bool, string?) UpdateAppointmentStatus(int appointmentId, string status);
        (bool, string?, DoctorSchedule?) GetScheduleByFilter(Expression<Func<DoctorSchedule, bool>> filter);
        (bool, string?, List<MedicalRecord>?) GetMedicalRecords(Expression<Func<MedicalRecord, bool>> filter);
    }
}