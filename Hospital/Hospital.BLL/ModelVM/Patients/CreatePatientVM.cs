namespace Hospital.BLL.ModelVM.Patients
{
    public class CreatePatientVM
    {
        [Required]
        public Gender Gender { get; set; }
        [Required]
        public BloodType BloodType { get; set; }
        [Required]
        public DateTime BirthDate { get; set; }
        [Required]
        public string Allergies { get; set; } = "None";
    }
}
