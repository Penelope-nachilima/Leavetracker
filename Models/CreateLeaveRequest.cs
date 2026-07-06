namespace LeaveTracker.Api.Models
{
    public class CreateLeaveRequest
    {
        public string EmployeeCode { get; set; } = string.Empty;
        public string LeaveType { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal RequestedDays { get; set; }
        public string? Reason { get; set; }
    }
}
