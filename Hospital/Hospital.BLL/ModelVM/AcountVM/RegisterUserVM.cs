using System.ComponentModel.DataAnnotations;
using Hospital.DAL.Enum;
namespace Hospital.BLL.ModelVM.AcountVM
{
    public class RegisterUserVM
    {
        [Required, MinLength(6)]
        public string FullName { get; set; }
        [Required]
        public string UserName { get; set; }

        [Required]
        public string Password { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        // Patient Properties
        public string? Allergies { get; set; }
        public DateTime? BirthDate { get; set; }
        public Gender? Gender { get; set; }
        public BloodType? BloodType { get; set; }

        public string? Specialization { get; set; }
        public string? LicenseNumber { get; set; }
        public decimal? Price { get; set; }

        // Nurse Properties
        public string? Shift { get; set; }
        public string? Department { get; set; }
        public string? NurseLicenseNumber { get; set; }


        [Required]
        public Hospital.DAL.Enum.Role Role { get; set; }
    }
}