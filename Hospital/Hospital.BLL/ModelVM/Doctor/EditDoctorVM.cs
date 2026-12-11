
namespace Hospital.BLL.ModelVM.Doctor
{
    public class EditDoctorVM
    {
        public string DoctorId { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        public decimal Price { get; set; }
    }
}
