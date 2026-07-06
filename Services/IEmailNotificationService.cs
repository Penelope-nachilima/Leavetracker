using LeaveTracker.Api.Models;

namespace LeaveTracker.Api.Services
{
    public interface IEmailNotificationService
    {
        Task SendLeaveRequestSubmittedAsync(
            LeaveUtilizationRequest request,
            string employeeName,
            string? employeeEmail,
            string? supervisorName,
            string? supervisorEmail);

        Task SendLeaveRequestDecisionAsync(
            LeaveUtilizationRequest request,
            string employeeName,
            string? employeeEmail,
            string supervisorName,
            string? supervisorEmail,
            string? decisionReason);
    }
}
