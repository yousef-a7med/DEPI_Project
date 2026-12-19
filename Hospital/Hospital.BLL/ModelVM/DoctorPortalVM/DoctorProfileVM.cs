
namespace Hospital.PL.Models
{
    public class DoctorProfileVM
    {
        // الي الدكتور يقدر يعدلها 
        [Required(ErrorMessage = "Full name is required."), StringLength(100)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Specialization is required."), StringLength(100)]
        public string Specialization { get; set; } = "";

        [Range(0, 100000, ErrorMessage = "Price must be between 0 and 100000.")]
        public decimal Price { get; set; }

        // للعرض بس 
        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? LicenseNumber { get; set; }
    }
}