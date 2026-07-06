namespace LeaveTracker.Api.Models
{
    public class LeaveRequest
    {
        public int Id { get; set; }

        public string EmployeeId { get; set; } = string.Empty;

        public string LeaveType { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public int DaysRequested { get; set; }

        public string Status { get; set; } = "Pending";

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}