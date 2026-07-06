namespace LeaveTracker.Api.Models
{
    public class SageEmployee
    {
        public int EmployeeID { get; set; }

        public int? GenEntityID { get; set; }

        public string EmployeeCode { get; set; } = string.Empty;

        public int? ReportToEmployeeID { get; set; }
    }
}
