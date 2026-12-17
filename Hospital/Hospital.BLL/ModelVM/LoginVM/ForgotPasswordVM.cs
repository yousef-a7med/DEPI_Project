using System.ComponentModel.DataAnnotations;

namespace Hospital.BLL.ModelVM.LoginVM
{
    public class ForgotPasswordVM
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
