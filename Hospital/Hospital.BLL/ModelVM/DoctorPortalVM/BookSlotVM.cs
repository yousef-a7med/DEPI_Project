namespace Hospital.PL.Models
{
    public class BookSlotVM
    {
        public string ScheduleId { get; set; } = "";
        public string DoctorName { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string DayName { get; set; } = "";

        // الفترة اللي الدكتور فاتح فيها (مثلًا 09:00 AM - 12:00 PM)
        public string WindowText { get; set; } = "";

        // التواريخ القادمة لنفس اليوم (yyyy-MM-dd)
        public List<string> Dates { get; set; } = new();
        public string SelectedDate { get; set; } = "";

        // الساعات المتاحة في التاريخ المختار
        public List<SlotOption> Slots { get; set; } = new();
    }

    public class SlotOption
    {
        public string Value { get; set; } = "";   // 09:00
        public string Label { get; set; } = "";   // 09:00 AM - 10:00 AM
        public bool Taken { get; set; }
    }
}