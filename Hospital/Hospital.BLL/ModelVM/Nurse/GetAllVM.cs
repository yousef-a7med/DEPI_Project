namespace Hospital.BLL.ModelVM.Nurse
{
    public class GetAllNurseVM
    {
        public string NurseId { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? Shift { get; set; }
        public string? Department { get; set; }
        public string? LicenseNumber { get; set; }
    }
}
