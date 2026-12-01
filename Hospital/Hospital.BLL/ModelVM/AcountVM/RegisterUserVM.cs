using System;
using System.Collections.Generic;
using System.Text;

namespace Hospital.BLL.ModelVM.AcountVM
{
    public class RegisterUserVM
    {
        [Required,MinLength(6)]
        public string FullName { get; set; }

        public string Password { get; set; }
        public string Email { get; set; }
        [Required]
        public string  UserName { get; set; }

    }
}
