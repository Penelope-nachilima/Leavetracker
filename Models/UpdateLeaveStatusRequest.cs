namespace LeaveTracker.Api.Models
{
    public class UpdateLeaveStatusRequest
    {
        public string? SupervisorID { get; set; }
        public string? Reason { get; set; }
    }
}