using Hospital.BLL.ModelVM.Appointments;

namespace Hospital.BLL.Service.Implementation
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IAppointmentRepo appointmentRepo;

        public AppointmentService(IAppointmentRepo appointmentRepo)
        {
            this.appointmentRepo = appointmentRepo;
        }

        public (bool, string?) Create(CreateAppointmentVM createAppointmentVM)
        {
            try
            {
                if (createAppointmentVM is null)
                    return (false, "Invalid appointment data");

                if (createAppointmentVM.AppointmentDate == default)
                    return (false, "Invalid appointment date");

                var newAppointment = new Appointment
                {
                    AppointmentDate = createAppointmentVM.AppointmentDate,
                    StartTime = createAppointmentVM.StartTime,
                    EndTime = createAppointmentVM.EndTime,
                    Status = string.IsNullOrWhiteSpace(createAppointmentVM.Status) ? "Pending" : createAppointmentVM.Status,
                    Notes = createAppointmentVM.Notes,
                    DoctorId = createAppointmentVM.DoctorId,
                    PatientId = createAppointmentVM.PatientId,
                    NurseId = string.IsNullOrWhiteSpace(createAppointmentVM.NurseId) ? null : createAppointmentVM.NurseId,
                    CreatedOn = DateTime.Now
                };

                var repoResult = appointmentRepo.Create(newAppointment);
                if (repoResult.Item1)
                    return (false, repoResult.Item2);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool, string?, AppointmentVM?) Delete(string AppointmentID)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AppointmentID) || !int.TryParse(AppointmentID, out int id))
                    return (false, "Invalid appointment ID", null);

                var result = appointmentRepo.GetById(id);

                if (result.Item3 is null)
                    return (false, result.Item2 ?? "Appointment not found", null);

                var deletedAppointmentVm = new AppointmentVM
                {
                    AppointmentId = result.Item3.AppointmentId,
                    AppointmentDate = result.Item3.AppointmentDate,
                    StartTime = result.Item3.StartTime,
                    EndTime = result.Item3.EndTime,
                    Status = result.Item3.Status,
                    Notes = result.Item3.Notes,
                    DoctorId = result.Item3.DoctorId,
                    PatientId = result.Item3.PatientId,
                    NurseId = result.Item3.NurseId
                };

                var delResult = appointmentRepo.Delete(id);
                if (delResult.Item1)
                    return (false, delResult.Item2, null);

                return (true, null, deletedAppointmentVm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, EditAppointmentVM?) Edit(EditAppointmentVM editAppointmentVM)
        {
            try
            {
                if (editAppointmentVM is null)
                    return (false, "Invalid appointment data", null);

                if (editAppointmentVM.AppointmentDate == default)
                    return (false, "Invalid appointment date", null);

                int id = editAppointmentVM.AppointmentId;
                var oldAppointment = appointmentRepo.GetById(id);

                if (oldAppointment.Item3 is null)
                    return (false, oldAppointment.Item2 ?? "Appointment not found", null);

                var newEditAppointment = new Appointment
                {
                    AppointmentDate = editAppointmentVM.AppointmentDate,
                    StartTime = editAppointmentVM.StartTime,
                    EndTime = editAppointmentVM.EndTime,
                    Status = string.IsNullOrWhiteSpace(editAppointmentVM.Status) ? "Pending" : editAppointmentVM.Status,
                    Notes = editAppointmentVM.Notes,
                    DoctorId = editAppointmentVM.DoctorId,
                    PatientId = editAppointmentVM.PatientId,
                    NurseId = string.IsNullOrWhiteSpace(editAppointmentVM.NurseId) ? null : editAppointmentVM.NurseId
                };

                var editResult = appointmentRepo.Edit(newEditAppointment, oldAppointment.Item3.AppointmentId);
                if (editResult.Item1)
                    return (false, editResult.Item2, null);

                return (true, null, editAppointmentVM);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool, string?, List<GetAllAppointmentVM>?) GetAll()
        {
            try
            {
                var result = appointmentRepo.GetAll(a => true);

                if (result.Item1)
                    return (false, result.Item2 ?? "No appointments found", new List<GetAllAppointmentVM>());

                var getAllAppointmentVm = result.Item3?
                    .Select(a => new GetAllAppointmentVM
                    {
                        AppointmentId = a.AppointmentId,
                        AppointmentDate = a.AppointmentDate,
                        StartTime = a.StartTime,
                        EndTime = a.EndTime,
                        Status = a.Status ?? "Pending",
                        DoctorName = a.Doctor?.User?.FullName ?? a.DoctorId ?? "",
                        PatientName = a.Patient?.User?.FullName ?? a.Patient?.UserName ?? a.PatientId ?? "",
                        DoctorId = a.DoctorId,
                        PatientId = a.PatientId,
                        NurseId = a.NurseId,
                        Notes = a.Notes,
                        CreatedOn = a.CreatedOn
                    })
                    .ToList() ?? new List<GetAllAppointmentVM>();

                return (true, null, getAllAppointmentVm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new List<GetAllAppointmentVM>());
            }
        }

        public (bool, string?, AppointmentVM?) Save(AppointmentVM appointmentVM)
        {
            try
            {
                if (appointmentVM is null)
                    return (false, "Invalid appointment data", new AppointmentVM());

                if (appointmentVM.AppointmentDate == default)
                    return (false, "Invalid appointment date", new AppointmentVM());

                var existingAppointment = appointmentRepo.GetById(appointmentVM.AppointmentId);

                if (existingAppointment.Item3 is not null)
                {
                    var updatedAppointment = new Appointment
                    {
                        AppointmentDate = appointmentVM.AppointmentDate,
                        StartTime = appointmentVM.StartTime,
                        EndTime = appointmentVM.EndTime,
                        Status = string.IsNullOrWhiteSpace(appointmentVM.Status) ? "Pending" : appointmentVM.Status,
                        Notes = appointmentVM.Notes,
                        DoctorId = appointmentVM.DoctorId,
                        PatientId = appointmentVM.PatientId,
                        NurseId = string.IsNullOrWhiteSpace(appointmentVM.NurseId) ? null : appointmentVM.NurseId
                    };
                    var editResult = appointmentRepo.Edit(updatedAppointment, existingAppointment.Item3.AppointmentId);
                    if (editResult.Item1)
                        return (false, editResult.Item2, new AppointmentVM());
                }
                else
                {
                    var newAppointment = new Appointment
                    {
                        AppointmentDate = appointmentVM.AppointmentDate,
                        StartTime = appointmentVM.StartTime,
                        EndTime = appointmentVM.EndTime,
                        Status = string.IsNullOrWhiteSpace(appointmentVM.Status) ? "Pending" : appointmentVM.Status,
                        Notes = appointmentVM.Notes,
                        DoctorId = appointmentVM.DoctorId,
                        PatientId = appointmentVM.PatientId,
                        NurseId = string.IsNullOrWhiteSpace(appointmentVM.NurseId) ? null : appointmentVM.NurseId,
                        CreatedOn = DateTime.Now
                    };
                    var createResult = appointmentRepo.Create(newAppointment);
                    if (createResult.Item1)
                        return (false, createResult.Item2, new AppointmentVM());
                }

                return (true, null, appointmentVM);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new AppointmentVM());
            }
        }
    }
}
