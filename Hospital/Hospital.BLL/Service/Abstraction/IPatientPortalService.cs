using Hospital.BLL.ModelVM.Patients;
using Hospital.DAL.Entities;
using Hospital.PL.Models;

namespace Hospital.BLL.Service.Abstraction
{
    public interface IPatientPortalService
    {
        public (bool, string?, List<Doctor>?) GetDoctors();
        public (bool, string?, GetAllPatientVM?) GetProfile(string patientId);
        public (bool, string?, List<Appointment>?) GetAppointments(string patientId);
        public (bool, string?, EditPatientVM?) UpdateProfile(EditPatientVM model);
        public (bool, string?, PatientVM?) DeleteProfile(string patientId);
        public (bool, string?) CancelAppointment(int appointmentId, string patientId);
        public (bool, string?, BookSlotVM?) GetBookingSlots(string scheduleId, string? date);
        public (bool, string?) BookAppointment(string patientId, string scheduleId, string date, string time);
        public (bool, string?, PatientHistoryVM?) GetMedicalHistory(string patientId);
    }
}