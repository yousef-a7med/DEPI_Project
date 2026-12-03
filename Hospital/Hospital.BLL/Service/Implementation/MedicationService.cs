using Hospital.BLL.ModelVM.Medications;
using Hospital.DAL.Entities;
using Hospital.DAL.Repo.Abstraction;
using Hospital.BLL.Service.Abstraction;

namespace Hospital.BLL.Service.Implementation;

public class MedicationService : IMedicationService
{
    private readonly IMedicationRepo medicationRepo;

    public MedicationService(IMedicationRepo medicationRepo)
    {
        this.medicationRepo = medicationRepo;
    }

    public (bool, string?) Create(CreateMedicationVM createMedicationVM)
    {
        try
        {
            if (createMedicationVM is null)
                return (false, "Invalid medication data");

            var validationMessage = ValidateMedication(
                createMedicationVM.Name,
                createMedicationVM.StockQuantity,
                createMedicationVM.UnitPrice,
                createMedicationVM.ExpiryDate);

            if (validationMessage is not null)
                return (false, validationMessage);

            var newMedication = new Medication
            {
                Name = createMedicationVM.Name.Trim(),
                StockQuantity = createMedicationVM.StockQuantity,
                UnitPrice = createMedicationVM.UnitPrice,
                ExpiryDate = createMedicationVM.ExpiryDate
            };

            var result = medicationRepo.Create(newMedication);
            if (result.Item1)
                return (false, result.Item2 ?? "Medication could not be added");

            if (newMedication.MedicationId <= 0)
                return (false, "Medication was not saved successfully");

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public (bool, string?, EditMedicationVM?) Edit(EditMedicationVM editMedicationVM)
    {
        try
        {
            if (editMedicationVM is null)
                return (false, "Invalid medication data", null);

            if (editMedicationVM.MedicationId <= 0)
                return (false, "Invalid medication ID", null);

            var validationMessage = ValidateMedication(
                editMedicationVM.Name,
                editMedicationVM.StockQuantity,
                editMedicationVM.UnitPrice,
                editMedicationVM.ExpiryDate);

            if (validationMessage is not null)
                return (false, validationMessage, null);

            var oldMedication = medicationRepo.GetById(editMedicationVM.MedicationId);
            if (oldMedication.Item1 || oldMedication.Item3 is null)
                return (false, oldMedication.Item2 ?? "Medication not found", null);

            var updatedMedication = new Medication
            {
                Name = editMedicationVM.Name.Trim(),
                StockQuantity = editMedicationVM.StockQuantity,
                UnitPrice = editMedicationVM.UnitPrice,
                ExpiryDate = editMedicationVM.ExpiryDate
            };

            var result = medicationRepo.Edit(updatedMedication, editMedicationVM.MedicationId);
            if (result.Item1)
                return (false, result.Item2 ?? "Medication could not be updated", null);

            return (true, null, editMedicationVM);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, MedicationVM?) Delete(string medicationId)
    {
        try
        {
            if (!int.TryParse(medicationId, out int id) || id <= 0)
                return (false, "Invalid medication ID", null);

            var existingMedication = medicationRepo.GetById(id);
            if (existingMedication.Item1 || existingMedication.Item3 is null)
                return (false, existingMedication.Item2 ?? "Medication not found", null);

            var medicationVM = Map(existingMedication.Item3);
            var result = medicationRepo.Delete(id);

            if (result.Item1)
                return (false, result.Item2 ?? "Medication could not be deleted", null);

            return (true, null, medicationVM);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, MedicationVM?) GetById(string medicationId)
    {
        try
        {
            if (!int.TryParse(medicationId, out int id) || id <= 0)
                return (false, "Invalid medication ID", null);

            var result = medicationRepo.GetById(id);
            if (result.Item1 || result.Item3 is null)
                return (false, result.Item2 ?? "Medication not found", null);

            return (true, null, Map(result.Item3));
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, List<GetAllMedicationVM>?) GetAll()
    {
        try
        {
            var result = medicationRepo.GetAll();
            if (result.Item1 || result.Item3 is null)
                return (false, result.Item2 ?? "No medications found", new List<GetAllMedicationVM>());

            var medications = result.Item3.Select(m => new GetAllMedicationVM
            {
                MedicationId = m.MedicationId,
                Name = m.Name,
                StockQuantity = m.StockQuantity,
                UnitPrice = m.UnitPrice,
                ExpiryDate = m.ExpiryDate
            }).ToList();

            return (true, null, medications);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, new List<GetAllMedicationVM>());
        }
    }

    public (bool, string?, MedicationVM?) Save(MedicationVM medicationVM)
    {
        try
        {
            if (medicationVM is null)
                return (false, "Invalid medication data", null);

            if (medicationVM.MedicationId < 0)
                return (false, "Invalid medication ID", null);

            var validationMessage = ValidateMedication(
                medicationVM.Name,
                medicationVM.StockQuantity,
                medicationVM.UnitPrice,
                medicationVM.ExpiryDate);

            if (validationMessage is not null)
                return (false, validationMessage, null);

            if (medicationVM.MedicationId > 0)
            {
                var existing = medicationRepo.GetById(medicationVM.MedicationId);
                if (existing.Item1 || existing.Item3 is null)
                    return (false, existing.Item2 ?? "Medication not found", null);

                var updatedMedication = new Medication
                {
                    Name = medicationVM.Name.Trim(),
                    StockQuantity = medicationVM.StockQuantity,
                    UnitPrice = medicationVM.UnitPrice,
                    ExpiryDate = medicationVM.ExpiryDate
                };

                var updateResult = medicationRepo.Edit(updatedMedication, medicationVM.MedicationId);
                if (updateResult.Item1)
                    return (false, updateResult.Item2 ?? "Medication could not be updated", null);

                return (true, null, medicationVM);
            }

            var newMedication = new Medication
            {
                Name = medicationVM.Name.Trim(),
                StockQuantity = medicationVM.StockQuantity,
                UnitPrice = medicationVM.UnitPrice,
                ExpiryDate = medicationVM.ExpiryDate
            };

            var createResult = medicationRepo.Create(newMedication);
            if (createResult.Item1)
                return (false, createResult.Item2 ?? "Medication could not be added", null);

            if (newMedication.MedicationId <= 0)
                return (false, "Medication was not saved successfully", null);

            medicationVM.MedicationId = newMedication.MedicationId;
            return (true, null, medicationVM);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    private static string? ValidateMedication(string? name, int stockQuantity, decimal unitPrice, DateTime? expiryDate)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Medication name is required";

        var normalizedName = name.Trim();
        if (normalizedName.Length < 2 || normalizedName.Length > 150)
            return "Medication name must be between 2 and 150 characters";

        if (stockQuantity < 0)
            return "Stock quantity cannot be negative";

        if (unitPrice < 0)
            return "Unit price cannot be negative";

        if (expiryDate.HasValue && expiryDate.Value.Date < DateTime.Today)
            return "Expiry date cannot be in the past";

        return null;
    }

    private static MedicationVM Map(Medication medication)
    {
        return new MedicationVM
        {
            MedicationId = medication.MedicationId,
            Name = medication.Name,
            StockQuantity = medication.StockQuantity,
            UnitPrice = medication.UnitPrice,
            ExpiryDate = medication.ExpiryDate
        };
    }
}
