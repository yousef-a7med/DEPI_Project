using System.ComponentModel.DataAnnotations;

namespace Hospital.BLL.ModelVM.Nurse
{
    public class CreateNurseVM
    {
        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string Shift { get; set; } = "Morning (8 AM - 4 PM)";

        [Required, MaxLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        public string? UserID { get; set; }
    }
}
