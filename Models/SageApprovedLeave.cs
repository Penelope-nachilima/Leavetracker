namespace LeaveTracker.Api.Models
{
    public class SageApprovedLeave
    {
        public int ApprovedLeaveID { get; set; }
        public string EmployeeID { get; set; } = string.Empty;
        public string LeaveType { get; set; } = string.Empty;
        public int LeaveYear { get; set; }
        public decimal Entitlement { get; set; }
        public DateTime CycleStartDate { get; set; }
        public DateTime CycleEndDate { get; set; }
        public string ApprovalStatus { get; set; } = string.Empty;
    }
}