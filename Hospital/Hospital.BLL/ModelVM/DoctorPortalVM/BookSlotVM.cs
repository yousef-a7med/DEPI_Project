namespace Hospital.PL.Models
{
    public class BookSlotVM
    {
        public string ScheduleId { get; set; } = "";
        public string DoctorName { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string DayName { get; set; } = "";

        
        public string WindowText { get; set; } = "";

        public List<string> Dates { get; set; } = new();
        public string SelectedDate { get; set; } = "";

        
        public List<SlotOption> Slots { get; set; } = new();
    }

    public class SlotOption
    {
        public string Value { get; set; } = "";   
        public string Label { get; set; } = "";   
        public bool Taken { get; set; }
    }
}