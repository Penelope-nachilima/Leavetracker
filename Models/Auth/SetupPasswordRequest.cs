namespace LeaveTracker.Api.Models.Auth
{
    public class SetupPasswordRequest
    {
        public string Username { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
