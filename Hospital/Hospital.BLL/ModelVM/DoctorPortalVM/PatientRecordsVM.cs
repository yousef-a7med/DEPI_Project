namespace Hospital.PL.Models
{
    // ---------- قايمة المرضى ----------
    public class PatientsListVM
    {
        public List<PatientRow> Patients { get; set; } = new();
    }

    public class PatientRow
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public int TotalAppointments { get; set; }
        public int CompletedVisits { get; set; }
        public string LastAppointment { get; set; } = "";
    }

    // ---------- سجل مريض واحد ----------
    public class PatientHistoryVM
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Gender { get; set; } = "";
        public string BloodType { get; set; } = "";
        public string Allergies { get; set; } = "";
        public string BirthDate { get; set; } = "";
        public List<RecordVM> Records { get; set; } = new();
    }

    public class RecordVM
    {
        public string Date { get; set; } = "";
        public string DoctorName { get; set; } = "";       // بتظهر في صفحة المريض
        public string Symptoms { get; set; } = "";
        public string Diagnosis { get; set; } = "";
        public string TreatmentPlan { get; set; } = "";
        public List<RecordPrescriptionVM> Prescriptions { get; set; } = new();
    }

    public class RecordPrescriptionVM
    {
        public string Status { get; set; } = "";
        public string Instructions { get; set; } = "";
        public List<RxItemVM> Items { get; set; } = new();
    }

    public class RxItemVM
    {
        public string Medication { get; set; } = "";
        public int Quantity { get; set; }
        public string Frequency { get; set; } = "";
        public string Duration { get; set; } = "";
    }
}