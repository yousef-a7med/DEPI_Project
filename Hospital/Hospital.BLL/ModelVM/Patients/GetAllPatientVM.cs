namespace Hospital.BLL.ModelVM.Patients
{
    public class GetAllPatientVM
    {
        public string Id { get; set; } 
        public Gender Gender { get; set; }
        public BloodType BloodType { get; set; }
        public DateTime BirthDate { get; set; }
        public string Allergies { get; set; }
    }
}
