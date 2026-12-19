using System.ComponentModel.DataAnnotations;

namespace Hospital.BLL.ModelVM.Doctor
{
    public class CreatDoctorVM
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Specialization { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string? UserID { get; set; }
    }
}
