namespace LeaveTracker.Api.Models
{
    public class EmployeeSupervisor
    {
        public int EmployeeID { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string? EmployeeEmail { get; set; }
        public int? ReportToEmployeeID { get; set; }
        public string? SupervisorEmployeeCode { get; set; }
        public string? SupervisorName { get; set; }
        public string? SupervisorEmail { get; set; }
    }
}
