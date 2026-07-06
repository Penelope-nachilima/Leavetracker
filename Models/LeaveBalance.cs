namespace LeaveTracker.Api.Models
{
    public class LeaveBalance
    {
        public int ApprovedLeaveID { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string LeaveType { get; set; } = string.Empty;
        public int LeaveYear { get; set; }
        public decimal Entitlement { get; set; }
        public DateTime CycleStartDate { get; set; }
        public DateTime CycleEndDate { get; set; }
        public decimal TakenDays { get; set; }
        public decimal PendingDays { get; set; }
        public decimal RemainingDays { get; set; }
        public decimal AvailableToRequest { get; set; }
    }
}
