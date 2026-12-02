using Hospital.BLL.ModelVM.PrescriptionItems;
using Hospital.BLL.Service.Abstraction;
using Hospital.DAL.Entities;
using Hospital.DAL.Repo.Abstraction;

namespace Hospital.BLL.Service.Implementation;

public class PrescriptionItemService : IPrescriptionItemService
{
    private readonly IPrescriptionItemRepo prescriptionItemRepo;
    private readonly IPrescriptionRepo prescriptionRepo;
    private readonly IMedicationRepo medicationRepo;

    public PrescriptionItemService(
        IPrescriptionItemRepo prescriptionItemRepo,
        IPrescriptionRepo prescriptionRepo,
        IMedicationRepo medicationRepo)
    {
        this.prescriptionItemRepo = prescriptionItemRepo;
        this.prescriptionRepo = prescriptionRepo;
        this.medicationRepo = medicationRepo;
    }

    public (bool, string?) Create(CreatePrescriptionItemVM createPrescriptionItemVM)
    {
        try
        {
            if (createPrescriptionItemVM is null)
                return (false, "Invalid prescription item data");

            if (createPrescriptionItemVM.PrescriptionId <= 0)
                return (false, "A valid prescription ID is required");

            if (createPrescriptionItemVM.MedicationId <= 0)
                return (false, "A valid medication ID is required");

            var validationMessage = ValidatePrescriptionItemFields(
                createPrescriptionItemVM.Frequency,
                createPrescriptionItemVM.Quantity);

            if (validationMessage is not null)
                return (false, validationMessage);

            var referenceError = ValidateReferences(
                createPrescriptionItemVM.PrescriptionId,
                createPrescriptionItemVM.MedicationId);

            if (referenceError is not null)
                return (false, referenceError);

            var newPrescriptionItem = new PrescriptionItem
            {
                PrescriptionId = createPrescriptionItemVM.PrescriptionId,
                MedicationId = createPrescriptionItemVM.MedicationId,
                Frequency = createPrescriptionItemVM.Frequency.Trim(),
                Quantity = createPrescriptionItemVM.Quantity,
                Duration = createPrescriptionItemVM.Duration
            };

            var result = prescriptionItemRepo.Create(newPrescriptionItem);
            if (result.Item1 || newPrescriptionItem.PrescriptionItemId <= 0)
                return (false, result.Item2 ?? "Prescription item could not be added");

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public (bool, string?, EditPrescriptionItemVM?) Edit(EditPrescriptionItemVM editPrescriptionItemVM)
    {
        try
        {
            if (editPrescriptionItemVM is null)
                return (false, "Invalid prescription item data", null);

            if (editPrescriptionItemVM.PrescriptionItemId <= 0)
                return (false, "Invalid prescription item ID", null);

            var validationMessage = ValidatePrescriptionItemFields(
                editPrescriptionItemVM.Frequency,
                editPrescriptionItemVM.Quantity);

            if (validationMessage is not null)
                return (false, validationMessage, null);

            var existing = prescriptionItemRepo.GetById(editPrescriptionItemVM.PrescriptionItemId);
            if (existing.Item1 || existing.Item3 is null)
                return (false, existing.Item2 ?? "Prescription item not found", null);

            var updatedPrescriptionItem = new PrescriptionItem
            {
                Frequency = editPrescriptionItemVM.Frequency.Trim(),
                Quantity = editPrescriptionItemVM.Quantity,
                Duration = editPrescriptionItemVM.Duration
            };

            var result = prescriptionItemRepo.Edit(
                updatedPrescriptionItem,
                editPrescriptionItemVM.PrescriptionItemId);

            if (result.Item1)
                return (false, result.Item2 ?? "Prescription item could not be updated", null);

            return (true, null, editPrescriptionItemVM);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, PrescriptionItemVM?) Delete(string prescriptionItemId)
    {
        try
        {
            if (!int.TryParse(prescriptionItemId, out int id) || id <= 0)
                return (false, "Invalid prescription item ID", null);

            var existing = prescriptionItemRepo.GetById(id);
            if (existing.Item1 || existing.Item3 is null)
                return (false, existing.Item2 ?? "Prescription item not found", null);

            var deletedVM = Map(existing.Item3);
            var result = prescriptionItemRepo.Delete(id);

            if (result.Item1)
                return (false, result.Item2 ?? "Prescription item could not be deleted", null);

            return (true, null, deletedVM);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, PrescriptionItemVM?) GetById(string prescriptionItemId)
    {
        try
        {
            if (!int.TryParse(prescriptionItemId, out int id) || id <= 0)
                return (false, "Invalid prescription item ID", null);

            var result = prescriptionItemRepo.GetById(id);
            if (result.Item1 || result.Item3 is null)
                return (false, result.Item2 ?? "Prescription item not found", null);

            return (true, null, Map(result.Item3));
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    public (bool, string?, List<GetAllPrescriptionItemVM>?) GetAll()
    {
        try
        {
            var result = prescriptionItemRepo.GetAll(item => true);
            if (result.Item1 || result.Item3 is null)
                return (false, result.Item2 ?? "No prescription items found", new List<GetAllPrescriptionItemVM>());

            var items = result.Item3.Select(item => new GetAllPrescriptionItemVM
            {
                PrescriptionItemId = item.PrescriptionItemId,
                PrescriptionId = item.PrescriptionId,
                MedicationId = item.MedicationId,
                Frequency = item.Frequency,
                Quantity = item.Quantity,
                Duration = item.Duration
            }).ToList();

            return (true, null, items);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, new List<GetAllPrescriptionItemVM>());
        }
    }

    public (bool, string?, PrescriptionItemVM?) Save(PrescriptionItemVM prescriptionItemVM)
    {
        try
        {
            if (prescriptionItemVM is null)
                return (false, "Invalid prescription item data", null);

            if (prescriptionItemVM.PrescriptionItemId < 0)
                return (false, "Invalid prescription item ID", null);

            if (prescriptionItemVM.PrescriptionItemId > 0)
            {
                var existing = prescriptionItemRepo.GetById(prescriptionItemVM.PrescriptionItemId);
                if (existing.Item1 || existing.Item3 is null)
                    return (false, existing.Item2 ?? "Prescription item not found", null);

                var validationMessage = ValidatePrescriptionItemFields(
                    prescriptionItemVM.Frequency,
                    prescriptionItemVM.Quantity);

                if (validationMessage is not null)
                    return (false, validationMessage, null);

                var updatedItem = new PrescriptionItem
                {
                    Frequency = prescriptionItemVM.Frequency.Trim(),
                    Quantity = prescriptionItemVM.Quantity,
                    Duration = prescriptionItemVM.Duration
                };

                var updateResult = prescriptionItemRepo.Edit(
                    updatedItem,
                    prescriptionItemVM.PrescriptionItemId);

                if (updateResult.Item1)
                    return (false, updateResult.Item2 ?? "Prescription item could not be updated", null);

                return (true, null, Map(existing.Item3, prescriptionItemVM));
            }

            var createValidationMessage = ValidatePrescriptionItemFields(
                prescriptionItemVM.Frequency,
                prescriptionItemVM.Quantity);

            if (prescriptionItemVM.PrescriptionId is null or <= 0)
                return (false, "A valid prescription ID is required", null);

            if (prescriptionItemVM.MedicationId is null or <= 0)
                return (false, "A valid medication ID is required", null);

            if (createValidationMessage is not null)
                return (false, createValidationMessage, null);

            var referenceError = ValidateReferences(
                prescriptionItemVM.PrescriptionId!.Value,
                prescriptionItemVM.MedicationId!.Value);

            if (referenceError is not null)
                return (false, referenceError, null);

            var newItem = new PrescriptionItem
            {
                PrescriptionId = prescriptionItemVM.PrescriptionId,
                MedicationId = prescriptionItemVM.MedicationId,
                Frequency = prescriptionItemVM.Frequency.Trim(),
                Quantity = prescriptionItemVM.Quantity,
                Duration = prescriptionItemVM.Duration
            };

            var createResult = prescriptionItemRepo.Create(newItem);
            if (createResult.Item1 || newItem.PrescriptionItemId <= 0)
                return (false, createResult.Item2 ?? "Prescription item could not be added", null);

            return (true, null, Map(newItem));
        }
        catch (Exception ex)
        {
            return (false, ex.Message, null);
        }
    }

    private string? ValidateReferences(int prescriptionId, int medicationId)
    {
        var prescriptionResult = prescriptionRepo.GetById(prescriptionId);
        if (prescriptionResult.Item1 || prescriptionResult.Item3 is null)
            return "Prescription was not found";

        var medicationResult = medicationRepo.GetById(medicationId);
        if (medicationResult.Item1 || medicationResult.Item3 is null)
            return "Medication was not found";

        if (medicationResult.Item3.ExpiryDate.HasValue &&
            medicationResult.Item3.ExpiryDate.Value.Date < DateTime.Today)
            return "Expired medication cannot be added to a prescription";

        return null;
    }

    private static string? ValidatePrescriptionItemFields(string? frequency, int quantity)
    {
        if (string.IsNullOrWhiteSpace(frequency))
            return "Frequency is required";

        if (frequency.Trim().Length > 100)
            return "Frequency cannot exceed 100 characters";

        if (quantity <= 0)
            return "Quantity must be greater than zero";

        return null;
    }

    private static PrescriptionItemVM Map(PrescriptionItem item)
    {
        return new PrescriptionItemVM
        {
            PrescriptionItemId = item.PrescriptionItemId,
            PrescriptionId = item.PrescriptionId,
            MedicationId = item.MedicationId,
            Frequency = item.Frequency,
            Quantity = item.Quantity,
            Duration = item.Duration
        };
    }

    private static PrescriptionItemVM Map(PrescriptionItem item, PrescriptionItemVM values)
    {
        return new PrescriptionItemVM
        {
            PrescriptionItemId = item.PrescriptionItemId,
            PrescriptionId = item.PrescriptionId,
            MedicationId = item.MedicationId,
            Frequency = values.Frequency,
            Quantity = values.Quantity,
            Duration = values.Duration
        };
    }
}
