namespace Hospital.PL.Models
{
    public class VisitVM
    {
        public int AppointmentId { get; set; }
        public string PatientName { get; set; } = "";
        public string DateText { get; set; } = "";
        public string TimeText { get; set; } = "";
        public List<MedOption> Medications { get; set; } = new();

        public string? Symptoms { get; set; }
        public string? Diagnosis { get; set; }
        public string? TreatmentPlan { get; set; }
        public string? Instructions { get; set; }
        public List<PrescriptionLineVM> Items { get; set; } = new();
    }

    public class PrescriptionLineVM
    {
        public int MedicationId { get; set; }
        public int Quantity { get; set; } = 1;
        public string Frequency { get; set; } = "";
        public string? Duration { get; set; }
    }

    public class MedOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Stock { get; set; }
    }
}