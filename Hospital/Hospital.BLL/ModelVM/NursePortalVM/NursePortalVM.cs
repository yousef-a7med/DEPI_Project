namespace Hospital.BLL.ModelVM.NursePortalVM
{
    public class NursePortalVM
    {
        public string NurseId { get; set; } = "";
        public string NurseName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Department { get; set; } = "";
        public string Shift { get; set; } = "";
        public string LicenseNumber { get; set; } = "";

        public int TodayAppointmentsCount { get; set; }
        public int PendingPrescriptionsCount { get; set; }
        public int TotalPrescriptionsCount { get; set; }
        public int MedicalRecordsCount { get; set; }

        public List<string> AllowedShifts { get; set; } = new()
        {
            "Morning (8 AM - 4 PM)",
            "Evening (4 PM - 12 AM)",
            "Night (12 AM - 8 AM)"
        };

        public List<NurseAppointmentRow> TodayAppointments { get; set; } = new();
        public List<NurseAppointmentRow> UpcomingAppointments { get; set; } = new();
        public List<NursePrescriptionRow> Prescriptions { get; set; } = new();
        public List<NurseMedicalRecordRow> MedicalRecords { get; set; } = new();
    }

    public class NurseAppointmentRow
    {
        public int AppointmentId { get; set; }
        public string PatientName { get; set; } = "";
        public string BloodType { get; set; } = "-";
        public string Allergies { get; set; } = "-";
        public string DoctorName { get; set; } = "";
        public string Date { get; set; } = "";
        public string Time { get; set; } = "";
        public string Status { get; set; } = "";
        public bool IsAssignedToMe { get; set; }
        public bool CanAssist { get; set; }
        public bool CanRelease { get; set; }
        public bool CanCheckIn { get; set; }
    }

    public class NursePrescriptionRow
    {
        public int PrescriptionId { get; set; }
        public string PatientName { get; set; } = "";
        public string IssuedDate { get; set; } = "";
        public string Status { get; set; } = "";
        public string Instructions { get; set; } = "";
        public int ItemsCount { get; set; }
        public string ItemsSummary { get; set; } = "-";
    }

    public class NurseMedicalRecordRow
    {
        public int MedicalRecordId { get; set; }
        public string PatientName { get; set; } = "";
        public string Diagnosis { get; set; } = "";
        public string TreatmentPlan { get; set; } = "";
        public string CreatedAt { get; set; } = "";
    }
}
