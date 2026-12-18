using Hospital.BLL.ModelVM.MedicalRecords;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Hospital.DAL.Repo.Abstraction;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hospital.BLL.Service.Implementation
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IMedicalRecordRepo medicalRecordRepo;

        public MedicalRecordService(IMedicalRecordRepo medicalRecordRepo)
        {
            this.medicalRecordRepo = medicalRecordRepo;
        }

        public (bool, string?) Create(CreateMedicalRecordVM createRecordVM)
        {
            try
            {
                if (createRecordVM is null)
                    return (false, "Invalid medical record data");

                if (string.IsNullOrWhiteSpace(createRecordVM.Diagnosis))
                    return (false, "Diagnosis is required");

                var newRecord = new MedicalRecord
                {
                    AppointmentId = createRecordVM.AppointmentId,
                    Symptoms = createRecordVM.Symptoms,
                    Diagnosis = createRecordVM.Diagnosis,
                    TreatmentPlan = createRecordVM.TreatmentPlan,
                    DoctorId = string.IsNullOrWhiteSpace(createRecordVM.DoctorId) ? null : createRecordVM.DoctorId,
                    NurseId = string.IsNullOrWhiteSpace(createRecordVM.NurseId) ? null : createRecordVM.NurseId,
                    CreatedAt = DateTime.Now,
                    CreatedOn = DateTime.Now
                };

                var createResult = medicalRecordRepo.Create(newRecord);
                if (createResult.Item1)
                    return (false, createResult.Item2);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex.InnerException?.Message ?? ex.Message);
            }
        }

        public (bool, string?, List<GetAllMedicalRecordVM>?) GetAll()
        {
            try
            {
                var result = medicalRecordRepo.GetAll(r => true);

                if (result.Item1)
                    return (false, result.Item2 ?? "Error loading medical records", new List<GetAllMedicalRecordVM>());

                var list = result.Item3?
                    .Select(r => new GetAllMedicalRecordVM
                    {
                        MedicalRecordId = r.MedicalRecordId,
                        AppointmentId = r.AppointmentId,
                        Diagnosis = r.Diagnosis,
                        DoctorId = r.DoctorId,
                        DoctorName = r.Doctor?.User?.FullName ?? r.DoctorId,
                        CreatedAt = r.CreatedAt,
                        CreatedOn = r.CreatedOn
                    }).ToList() ?? new List<GetAllMedicalRecordVM>();

                return (true, null, list);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, new List<GetAllMedicalRecordVM>());
            }
        }

        public (bool, string?, EditMedicalRecordVM?) Edit(EditMedicalRecordVM editRecordVM)
        {
            try
            {
                if (editRecordVM is null)
                    return (false, "Invalid medical record data", null);

                if (editRecordVM.MedicalRecordId <= 0)
                    return (false, "Invalid record ID", null);

                if (string.IsNullOrWhiteSpace(editRecordVM.Diagnosis))
                    return (false, "Diagnosis is required", null);

                var oldRecord = medicalRecordRepo.GetByID(editRecordVM.MedicalRecordId);

                if (oldRecord.Item1 || oldRecord.Item3 is null)
                    return (false, oldRecord.Item2 ?? "Medical record not found", null);

                var updatedEntity = new MedicalRecord
                {
                    AppointmentId = editRecordVM.AppointmentId,
                    Symptoms = editRecordVM.Symptoms,
                    Diagnosis = editRecordVM.Diagnosis,
                    TreatmentPlan = editRecordVM.TreatmentPlan,
                    DoctorId = string.IsNullOrWhiteSpace(editRecordVM.DoctorId) ? null : editRecordVM.DoctorId,
                    NurseId = string.IsNullOrWhiteSpace(editRecordVM.NurseId) ? null : editRecordVM.NurseId
                };

                var editResult = medicalRecordRepo.Edit(updatedEntity, oldRecord.Item3.MedicalRecordId);

                if (editResult.Item1)
                    return (false, editResult.Item2, null);

                return (true, null, editRecordVM);
            }
            catch (Exception ex)
            {
                return (false, ex.InnerException?.Message ?? ex.Message, null);
            }
        }

        public (bool, string?, MedicalRecordVM?) Delete(int RecordID)
        {
            try
            {
                if (RecordID <= 0)
                    return (false, "Invalid record ID", null);

                var existing = medicalRecordRepo.GetByID(RecordID);

                if (existing.Item1 || existing.Item3 is null)
                    return (false, existing.Item2 ?? "Medical record not found", null);

                var deletedVm = new MedicalRecordVM
                {
                    MedicalRecordId = existing.Item3.MedicalRecordId,
                    Diagnosis = existing.Item3.Diagnosis,
                    TreatmentPlan = existing.Item3.TreatmentPlan,
                    DoctorId = existing.Item3.DoctorId
                };

                var delResult = medicalRecordRepo.Delete(RecordID);

                if (delResult.Item1)
                    return (false, delResult.Item2, null);

                return (true, null, deletedVm);
            }
            catch (Exception ex)
            {
                return (false, ex.InnerException?.Message ?? ex.Message, null);
            }
        }

        public (bool, string?, MedicalRecordVM?) Save(MedicalRecordVM recordVM)
        {
            return (false, "Not implemented", null);
        }
    }
}
