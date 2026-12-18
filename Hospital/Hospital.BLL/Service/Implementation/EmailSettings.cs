using MailKit.Security;

namespace Hospital.BLL.Service.Implementation
{
    public class EmailSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string DisplayName { get; set; } = "Hospital HMS";
        public string From { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public SecureSocketOptions SecureSocket { get; set; } = SecureSocketOptions.StartTls;
    }
}
