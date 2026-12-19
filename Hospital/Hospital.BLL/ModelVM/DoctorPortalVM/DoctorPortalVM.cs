namespace Hospital.PL.Models
{
    public class DoctorPortalVM
    {
        public string DoctorName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string LicenseNumber { get; set; } = "";
        public decimal Price { get; set; }

        public int TodayCount { get; set; }
        public int PendingCount { get; set; }
        public int PatientsCount { get; set; }
        public int CompletedThisMonth { get; set; }
        //دول عشاااان المواعيد 
        public List<AppointmentRow> Today { get; set; } = new();
        public List<AppointmentRow> Upcoming { get; set; } = new();
        public List<AppointmentRow> Overdue { get; set; } = new();
        public List<ScheduleRow> Schedule { get; set; } = new();
    }

    public class AppointmentRow
    {
        public string Id { get; set; } 
        public string PatientName { get; set; } = "";
        public string Date { get; set; } = "";
        public string Time { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class ScheduleRow
    {
        public string Id { get; set; } = "";
        public string Day { get; set; } = "";
        public string Time { get; set; } = "";
        public bool IsAvailable { get; set; }
    }
}