namespace LeaveTracker.Api.Models
{
    public class LeaveUtilizationRequest
    {
        public int UtilizationRequestID { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string LeaveType { get; set; } = string.Empty;
        public int LeaveYear { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal DaysRequested { get; set; }
        public string? Reason { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime RequestDate { get; set; }
    }
}
