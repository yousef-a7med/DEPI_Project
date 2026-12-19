using System.Globalization;
using Hospital.BLL.ModelVM.Patients;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Hospital.DAL.Enum;
using Hospital.DAL.Repo.Abstraction;
using Hospital.PL.Models;

namespace Hospital.BLL.Service.Implementation
{
    public class PatientPortalService : IPatientPortalService
    {
        private static readonly TimeSpan SlotLength = TimeSpan.FromHours(1);
        private readonly IPatientPortalRepo portalRepo;
        private readonly IPatientService patientService;

        public PatientPortalService(IPatientPortalRepo portalRepo, IPatientService patientService)
        {
            this.portalRepo = portalRepo;
            this.patientService = patientService;
        }

        private string? ResolvePatientId(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;

            var byId = portalRepo.GetPatientByFilter(p => p.ID == key);
            if (byId.Item1 && byId.Item3 is not null)
                return byId.Item3.ID;

            var byUser = portalRepo.GetPatientByFilter(p => p.UserID == key);
            if (byUser.Item1 && byUser.Item3 is not null)
                return byUser.Item3.ID;

            var byEmail = portalRepo.GetPatientByFilter(p => p.Email == key);
            if (byEmail.Item1 && byEmail.Item3 is not null)
                return byEmail.Item3.ID;

            return null;
        }

        private static DayOfWeek ToSystemDay(DaysOfWeek d) => d switch
        {
            DaysOfWeek.Saturday => DayOfWeek.Saturday,
            DaysOfWeek.Sunday => DayOfWeek.Sunday,
            DaysOfWeek.Monday => DayOfWeek.Monday,
            DaysOfWeek.Tuesday => DayOfWeek.Tuesday,
            DaysOfWeek.Wednesday => DayOfWeek.Wednesday,
            DaysOfWeek.Thursday => DayOfWeek.Thursday,
            _ => DayOfWeek.Friday
        };

        private static List<DateTime> UpcomingDates(DaysOfWeek day, int count = 4)
        {
            var target = ToSystemDay(day);
            var today = DateTime.Today;
            var first = today.AddDays(((int)target - (int)today.DayOfWeek + 7) % 7);
            return Enumerable.Range(0, count).Select(i => first.AddDays(7 * i)).ToList();
        }

        private static string Fmt(TimeSpan t) =>
            DateTime.Today.Add(t).ToString("hh:mm tt", CultureInfo.InvariantCulture);

        public (bool, string?, List<Doctor>?) GetDoctors()
        {
            try
            {
                var res = portalRepo.GetDoctorsWithSchedules();
                return res.Item1
                    ? (true, null, res.Item3 ?? new List<Doctor>())
                    : (false, res.Item2 ?? "Failed to load doctors.", new List<Doctor>());
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new List<Doctor>());
            }
        }

        public (bool, string?, GetAllPatientVM?) GetProfile(string patientId)
        {
            try
            {
                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "Patient profile not found.", null);

                var allRes = patientService.GetAll();
                if (!allRes.Item1 || allRes.Item3 is null)
                    return (false, allRes.Item2 ?? "Failed to load patient profile.", null);

                var vm = allRes.Item3.FirstOrDefault(p => p.Id == id);
                return vm is null
                    ? (false, "Patient profile not found.", null)
                    : (true, null, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, List<Appointment>?) GetAppointments(string patientId)
        {
            try
            {
                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (true, null, new List<Appointment>());

                var res = portalRepo.GetAppointments(a => a.PatientId == id && a.Status != "Cancelled");
                return res.Item1
                    ? (true, null, res.Item3 ?? new List<Appointment>())
                    : (false, res.Item2 ?? "Failed to load appointments.", new List<Appointment>());
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new List<Appointment>());
            }
        }

        public (bool, string?, EditPatientVM?) UpdateProfile(EditPatientVM model)
        {
            try
            {
                if (model is null)
                    return (false, "Invalid patient data.", null);

                var id = ResolvePatientId(model.ID);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "Patient profile not found.", null);

                model.ID = id;
                return patientService.Edit(model);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, PatientVM?) DeleteProfile(string patientId)
        {
            try
            {
                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "Patient profile not found.", null);

                return patientService.Delete(id);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?) CancelAppointment(int appointmentId, string patientId)
        {
            try
            {
                if (appointmentId <= 0)
                    return (false, "Invalid appointment ID.");

                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "Appointment not found.");

                var apptRes = portalRepo.GetAppointmentByFilter(a =>
                    a.AppointmentId == appointmentId && a.PatientId == id);

                if (!apptRes.Item1 || apptRes.Item3 is null)
                    return (false, apptRes.Item2 ?? "Appointment not found.");

                var updateRes = portalRepo.UpdateAppointmentStatus(appointmentId, "Cancelled");
                return updateRes.Item1
                    ? (true, "Appointment cancelled successfully.")
                    : (false, updateRes.Item2 ?? "Failed to cancel appointment.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool, string?, BookSlotVM?) GetBookingSlots(string scheduleId, string? date)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(scheduleId))
                    return (false, "Selected schedule slot was not found.", null);

                var scheduleRes = portalRepo.GetScheduleByFilter(s =>
                    s.DoctorScheduleId == scheduleId && s.IsAvailable);

                if (!scheduleRes.Item1 || scheduleRes.Item3?.Doctor is null)
                    return (false, scheduleRes.Item2 ?? "Selected schedule slot was not found.", null);

                var schedule = scheduleRes.Item3;
                var dates = UpcomingDates(schedule.DayOfWeek);
                var selected = dates.FirstOrDefault(d => d.ToString("yyyy-MM-dd") == date);
                if (selected == default) selected = dates[0];

                var dayStart = selected.Date;
                var dayEnd = dayStart.AddDays(1);

                var bookedRes = portalRepo.GetAppointments(a =>
                    a.DoctorId == schedule.DoctorId &&
                    a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd &&
                    a.Status != "Cancelled");

                if (!bookedRes.Item1)
                    return (false, bookedRes.Item2 ?? "Failed to load booked slots.", null);

                var booked = (bookedRes.Item3 ?? new List<Appointment>())
                    .Select(a => (a.StartTime, a.EndTime))
                    .ToList();

                var slots = new List<SlotOption>();
                var cur = schedule.StartTime.ToTimeSpan();
                var windowEnd = schedule.EndTime.ToTimeSpan();
                var now = DateTime.Now;

                while (cur + SlotLength <= windowEnd)
                {
                    var passed = selected.Date == now.Date && cur <= now.TimeOfDay;
                    if (!passed)
                    {
                        var slotStart = selected.Date.Add(cur);
                        var slotEnd = slotStart.Add(SlotLength);
                        slots.Add(new SlotOption
                        {
                            Value = cur.ToString(@"hh\:mm"),
                            Label = $"{Fmt(cur)} - {Fmt(cur + SlotLength)}",
                            Taken = booked.Any(b => b.StartTime < slotEnd && slotStart < b.EndTime)
                        });
                    }
                    cur += SlotLength;
                }

                var vm = new BookSlotVM
                {
                    ScheduleId = schedule.DoctorScheduleId,
                    DoctorName = schedule.Doctor.User?.FullName ?? schedule.Doctor.User?.UserName ?? "Doctor",
                    Specialization = schedule.Doctor.Specialization,
                    DayName = schedule.DayOfWeek.ToString(),
                    WindowText = $"{Fmt(schedule.StartTime.ToTimeSpan())} to {Fmt(windowEnd)}",
                    Dates = dates.Select(d => d.ToString("yyyy-MM-dd")).ToList(),
                    SelectedDate = selected.ToString("yyyy-MM-dd"),
                    Slots = slots
                };

                return (true, null, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?) BookAppointment(string patientId, string scheduleId, string date, string time)
        {
            try
            {
                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "No patient profile linked to your account was found.");

                if (string.IsNullOrWhiteSpace(scheduleId))
                    return (false, "Selected schedule slot was not found.");

                var scheduleRes = portalRepo.GetScheduleByFilter(s =>
                    s.DoctorScheduleId == scheduleId && s.IsAvailable);
                var schedule = scheduleRes.Item3;

                if (!scheduleRes.Item1 || schedule is null || string.IsNullOrWhiteSpace(schedule.DoctorId))
                    return (false, scheduleRes.Item2 ?? "Selected schedule slot was not found.");

                if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
                    !TimeSpan.TryParse(time, CultureInfo.InvariantCulture, out var t))
                    return (false, "Invalid date or time.");

                if (!UpcomingDates(schedule.DayOfWeek).Contains(day.Date))
                    return (false, "This date is not available for the selected schedule.");

                var winStart = schedule.StartTime.ToTimeSpan();
                var winEnd = schedule.EndTime.ToTimeSpan();
                if (t < winStart || t + SlotLength > winEnd || (t - winStart).TotalMinutes % 60 != 0)
                    return (false, "The selected time is outside the doctor's working hours.");

                var startDateTime = day.Date.Add(t);
                var endDateTime = startDateTime.Add(SlotLength);

                if (startDateTime <= DateTime.Now)
                    return (false, "You can't book a time in the past.");

                var doctorBusyRes = portalRepo.GetAppointmentByFilter(a =>
                    a.DoctorId == schedule.DoctorId &&
                    a.StartTime < endDateTime && startDateTime < a.EndTime &&
                    a.Status != "Cancelled");

                if (!doctorBusyRes.Item1)
                    return (false, doctorBusyRes.Item2 ?? "Failed to check doctor availability.");

                if (doctorBusyRes.Item3 is not null)
                    return (false, "Sorry, this time was just booked. Please choose another one.");

                var patientBusyRes = portalRepo.GetAppointmentByFilter(a =>
                    a.PatientId == id &&
                    a.StartTime < endDateTime && startDateTime < a.EndTime &&
                    a.Status != "Cancelled");

                if (!patientBusyRes.Item1)
                    return (false, patientBusyRes.Item2 ?? "Failed to check patient availability.");

                if (patientBusyRes.Item3 is not null)
                    return (false, "You already have an appointment at this time.");

                var appointment = new Appointment
                {
                    DoctorId = schedule.DoctorId,
                    PatientId = id,
                    AppointmentDate = day.Date,
                    StartTime = startDateTime,
                    EndTime = endDateTime,
                    Status = "Pending"
                };

                var addRes = portalRepo.AddAppointment(appointment);
                if (!addRes.Item1)
                    return (false, addRes.Item2 ?? "Failed to book appointment.");

                return (true, $"Your appointment is booked on {day:dddd, dd MMM yyyy} at {Fmt(t)}.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool, string?, PatientHistoryVM?) GetMedicalHistory(string patientId)
        {
            try
            {
                var id = ResolvePatientId(patientId);
                if (string.IsNullOrWhiteSpace(id))
                    return (false, "No patient profile linked to your account was found.", null);

                var patientRes = portalRepo.GetPatientByFilter(p => p.ID == id);
                var patient = patientRes.Item3;
                if (!patientRes.Item1 || patient is null)
                    return (false, patientRes.Item2 ?? "No patient profile linked to your account was found.", null);

                var recordsRes = portalRepo.GetMedicalRecords(r =>
                    r.Appointment != null && r.Appointment.PatientId == patient.ID);

                if (!recordsRes.Item1)
                    return (false, recordsRes.Item2 ?? "Failed to load medical records.", null);

                var records = recordsRes.Item3 ?? new List<MedicalRecord>();

                var vm = new PatientHistoryVM
                {
                    Id = patient.ID,
                    Name = patient.UserName ?? "",
                    Email = patient.Email ?? "",
                    Gender = $"{patient.Gender}",
                    BloodType = $"{patient.BloodType}".Replace("_Positive", "+").Replace("_Negative", "-"),
                    Allergies = patient.Allergies ?? "",
                    BirthDate = $"{patient.BirthDate:yyyy-MM-dd}",
                    Records = records.Select(r => new RecordVM
                    {
                        Date = r.CreatedAt.ToString("dddd, dd MMM yyyy - hh:mm tt"),
                        DoctorName = r.Doctor?.User?.FullName ?? r.Doctor?.User?.UserName ?? "Doctor",
                        Symptoms = r.Symptoms ?? "",
                        Diagnosis = r.Diagnosis ?? "",
                        TreatmentPlan = r.TreatmentPlan ?? "",
                        Prescriptions = (r.Prescriptions ?? new List<Prescription>()).Select(rx => new RecordPrescriptionVM
                        {
                            Status = rx.Status ?? "",
                            Instructions = rx.Instructions ?? "",
                            Items = (rx.PrescriptionItems ?? new List<PrescriptionItem>()).Select(i => new RxItemVM
                            {
                                Medication = i.Medication?.Name ?? "Unknown",
                                Quantity = i.Quantity,
                                Frequency = i.Frequency,
                                Duration = i.Duration ?? ""
                            }).ToList()
                        }).ToList()
                    }).ToList()
                };

                return (true, null, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }
    }
}