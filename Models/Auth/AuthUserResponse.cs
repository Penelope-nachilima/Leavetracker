namespace LeaveTracker.Api.Models.Auth
{
    public class AuthUserResponse
    {
        public int AppUserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? SupervisorEmployeeCode { get; set; }
        public string? SectionName { get; set; }
    }
}
