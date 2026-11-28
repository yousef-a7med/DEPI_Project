namespace Hospital.BLL.ModelVM.Users
{
    public class UserVM
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public Role Role { get; set; }
        public bool IsActive { get; set; }
    }
}
