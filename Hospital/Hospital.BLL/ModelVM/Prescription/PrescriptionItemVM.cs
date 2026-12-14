//using System.ComponentModel.DataAnnotations;

//namespace Hospital.BLL.ModelVM.Prescription;

//public class PrescriptionItemVM
//{
//    public int PrescriptionItemId { get; set; }
//    public int PrescriptionId { get; set; }
//    public int MedicationId { get; set; }
//    public string? MedicationName { get; set; }
//    public string Frequency { get; set; } = string.Empty;
//    public int Quantity { get; set; }
//    public string? Duration { get; set; }
//}

//public class CreatePrescriptionItemVM
//{
//    [Required]
//    public int PrescriptionId { get; set; }

//    [Required]
//    public int MedicationId { get; set; }

//    [Required, MaxLength(100)]
//    public string Frequency { get; set; } = string.Empty;

//    [Range(1, int.MaxValue)]
//    public int Quantity { get; set; }

//    [MaxLength(100)]
//    public string? Duration { get; set; }
//}

//public class EditPrescriptionItemVM
//{
//    [Required]
//    public int PrescriptionItemId { get; set; }

//    [Required]
//    public int PrescriptionId { get; set; }

//    [Required]
//    public int MedicationId { get; set; }

//    [Required, MaxLength(100)]
//    public string Frequency { get; set; } = string.Empty;

//    [Range(1, int.MaxValue)]
//    public int Quantity { get; set; }

//    [MaxLength(100)]
//    public string? Duration { get; set; }
//}

//public class GetAllPrescriptionItemVM
//{
//    public int PrescriptionItemId { get; set; }
//    public int PrescriptionId { get; set; }
//    public int MedicationId { get; set; }
//    public string? MedicationName { get; set; }
//    public string Frequency { get; set; } = string.Empty;
//    public int Quantity { get; set; }
//    public string? Duration { get; set; }
//}