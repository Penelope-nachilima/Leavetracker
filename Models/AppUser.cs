namespace LeaveTracker.Api.Models
{
    public class AppUser
    {
        public int AppUserID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? PasswordHash { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? SupervisorEmployeeCode { get; set; }
        public string? SectionName { get; set; }
        public bool IsActive { get; set; }
    }
}