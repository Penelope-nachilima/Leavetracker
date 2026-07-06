using System.Net;
using System.Net.Mail;
using LeaveTracker.Api.Models;
using LeaveTracker.Api.Options;
using Microsoft.Extensions.Options;

namespace LeaveTracker.Api.Services
{
    public class EmailNotificationService : IEmailNotificationService
    {
        private readonly ILogger<EmailNotificationService> _logger;
        private readonly SmtpSettings _smtpSettings;

        public EmailNotificationService(
            IOptions<SmtpSettings> smtpOptions,
            ILogger<EmailNotificationService> logger)
        {
            _logger = logger;
            _smtpSettings = smtpOptions.Value;
        }

        public Task SendLeaveRequestSubmittedAsync(
            LeaveUtilizationRequest request,
            string employeeName,
            string? employeeEmail,
            string? supervisorName,
            string? supervisorEmail)
        {
            var subject = $"Leave request submitted by {employeeName}";
            var body = $"""
                <p>Hello {supervisorName ?? "Supervisor"},</p>
                <p>{employeeName} has submitted a leave request.</p>
                <ul>
                  <li>Leave type: {request.LeaveType}</li>
                  <li>Start date: {request.StartDate:yyyy-MM-dd}</li>
                  <li>End date: {request.EndDate:yyyy-MM-dd}</li>
                  <li>Days requested: {request.DaysRequested}</li>
                  <li>Reason: {request.Reason ?? "Not provided"}</li>
                </ul>
                <p>Please log in to review the request.</p>
                """;

            return SendEmailAsync(subject, body, supervisorEmail, employeeEmail);
        }

        public Task SendLeaveRequestDecisionAsync(
            LeaveUtilizationRequest request,
            string employeeName,
            string? employeeEmail,
            string supervisorName,
            string? supervisorEmail,
            string? decisionReason)
        {
            var subject = $"Your leave request was {request.Status.ToLowerInvariant()}";
            var reasonLine = string.IsNullOrWhiteSpace(decisionReason)
                ? string.Empty
                : $"<p>Supervisor note: {decisionReason}</p>";

            var body = $"""
                <p>Hello {employeeName},</p>
                <p>Your leave request has been <strong>{request.Status}</strong>.</p>
                <ul>
                  <li>Leave type: {request.LeaveType}</li>
                  <li>Start date: {request.StartDate:yyyy-MM-dd}</li>
                  <li>End date: {request.EndDate:yyyy-MM-dd}</li>
                  <li>Days requested: {request.DaysRequested}</li>
                  <li>Supervisor: {supervisorName}</li>
                </ul>
                {reasonLine}
                <p>Please log in if you need to review the full request details.</p>
                """;

            return SendEmailAsync(subject, body, employeeEmail, supervisorEmail);
        }

        private async Task SendEmailAsync(string subject, string htmlBody, string? primaryRecipient, string? secondaryRecipient)
        {
            if (!_smtpSettings.Enabled)
            {
                _logger.LogInformation("SMTP notifications are disabled. Skipping email with subject {Subject}.", subject);
                return;
            }

            var recipients = new[] { primaryRecipient, secondaryRecipient }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (recipients.Count == 0)
            {
                _logger.LogWarning("No valid recipients found for email with subject {Subject}.", subject);
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_smtpSettings.FromAddress, _smtpSettings.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            foreach (var recipient in recipients)
            {
                message.To.Add(recipient!);
            }

            using var client = new SmtpClient(_smtpSettings.Host, _smtpSettings.Port)
            {
                EnableSsl = _smtpSettings.UseSsl
            };

            if (!string.IsNullOrWhiteSpace(_smtpSettings.Username))
            {
                client.Credentials = new NetworkCredential(_smtpSettings.Username, _smtpSettings.Password);
            }

            await client.SendMailAsync(message);
        }
    }
}
