using System.Security.Claims;
using LeaveTracker.Api.Data;
using LeaveTracker.Api.Models;
using LeaveTracker.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveTracker.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class LeaveController : ControllerBase
    {
        private readonly LeaveTrackerContext _context;
        private readonly SageContext _sageContext;
        private readonly IEmailNotificationService _emailNotificationService;
        private readonly ILogger<LeaveController> _logger;

        public LeaveController(
            LeaveTrackerContext context,
            SageContext sageContext,
            IEmailNotificationService emailNotificationService,
            ILogger<LeaveController> logger)
        {
            _context = context;
            _sageContext = sageContext;
            _emailNotificationService = emailNotificationService;
            _logger = logger;
        }

        [HttpGet("me/balance")]
        public Task<IActionResult> GetMyBalance()
        {
            var employeeCode = GetCurrentEmployeeCode();
            return GetBalance(employeeCode);
        }

        [HttpGet("{employeeCode}")]
        public async Task<IActionResult> GetBalance(string employeeCode)
        {
            if (!await CanAccessEmployeeAsync(employeeCode))
            {
                return Forbid();
            }

            try
            {
                var balance = await _context.LeaveBalances
                    .AsNoTracking()
                    .Where(x => x.EmployeeCode == employeeCode)
                    .OrderBy(x => x.LeaveType)
                    .ToListAsync();

                if (balance.Count == 0)
                    return NotFound($"No leave balance found for employee '{employeeCode}'.");

                return Ok(balance);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving balance for employee {EmployeeCode}.", employeeCode);
                return StatusCode(500, "An error occurred while retrieving leave balance.");
            }
        }

        [HttpGet("me/requests")]
        public Task<IActionResult> GetMyRequests()
        {
            var employeeCode = GetCurrentEmployeeCode();
            return GetRequestsByEmployee(employeeCode);
        }

        [HttpGet("requests/employee/{employeeCode}")]
        public async Task<IActionResult> GetRequestsByEmployee(string employeeCode)
        {
            if (!await CanAccessEmployeeAsync(employeeCode))
            {
                return Forbid();
            }

            try
            {
                var requests = await _context.LeaveUtilizationRequests
                    .AsNoTracking()
                    .Where(x => x.EmployeeCode == employeeCode)
                    .OrderByDescending(x => x.UtilizationRequestID)
                    .ToListAsync();

                return Ok(requests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving requests for employee {EmployeeCode}.", employeeCode);
                return StatusCode(500, "An error occurred while retrieving leave requests.");
            }
        }

        [Authorize(Roles = "Supervisor,Admin")]
        [HttpGet("supervisor/requests")]
        public Task<IActionResult> GetMySupervisorRequests()
        {
            var supervisorEmployeeCode = GetCurrentEmployeeCode();
            return GetRequestsBySupervisor(supervisorEmployeeCode);
        }

        [Authorize(Roles = "Supervisor,Admin")]
        [HttpGet("requests/supervisor/{supervisorEmployeeCode}")]
        public async Task<IActionResult> GetRequestsBySupervisor(string supervisorEmployeeCode)
        {
            if (!CanAccessSupervisor(supervisorEmployeeCode))
            {
                return Forbid();
            }

            try
            {
                var supervisorEmployees = await _sageContext.EmployeeSupervisors
                    .AsNoTracking()
                    .Where(x => x.SupervisorEmployeeCode == supervisorEmployeeCode)
                    .ToListAsync();

                var employeeCodes = supervisorEmployees
                    .Select(x => x.EmployeeCode)
                    .Distinct()
                    .ToList();

                if (employeeCodes.Count == 0)
                    return NotFound($"No employees found reporting to supervisor '{supervisorEmployeeCode}'.");

                var requests = await _context.LeaveUtilizationRequests
                    .AsNoTracking()
                    .Where(x => employeeCodes.Contains(x.EmployeeCode))
                    .OrderByDescending(x => x.UtilizationRequestID)
                    .ToListAsync();

                var employeeNamesByCode = supervisorEmployees
                    .GroupBy(x => x.EmployeeCode)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(x => x.EmployeeName).FirstOrDefault() ?? group.Key);

                var supervisorRequests = requests.Select(request => new SupervisorLeaveRequestDto
                {
                    UtilizationRequestID = request.UtilizationRequestID,
                    EmployeeCode = request.EmployeeCode,
                    EmployeeName = employeeNamesByCode.TryGetValue(request.EmployeeCode, out var employeeName)
                        ? employeeName
                        : request.EmployeeCode,
                    LeaveType = request.LeaveType,
                    LeaveYear = request.LeaveYear,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    DaysRequested = request.DaysRequested,
                    Reason = request.Reason,
                    Status = request.Status,
                    RequestDate = request.RequestDate
                });

                return Ok(supervisorRequests);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving requests for supervisor {SupervisorEmployeeCode}.", supervisorEmployeeCode);
                return StatusCode(500, "An error occurred while retrieving supervisor requests.");
            }
        }

        [Authorize(Roles = "Employee,Supervisor,Admin")]
        [HttpPost("request")]
        public async Task<IActionResult> CreateRequest([FromBody] CreateLeaveRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Request body is required.");

                var employeeCode = GetCurrentEmployeeCode();
                request.EmployeeCode = employeeCode;

                if (string.IsNullOrWhiteSpace(request.LeaveType))
                    return BadRequest("LeaveType is required.");

                if (request.RequestedDays <= 0)
                    return BadRequest("RequestedDays must be greater than zero.");

                if (request.EndDate < request.StartDate)
                    return BadRequest("EndDate cannot be earlier than StartDate.");

                var balance = await _context.LeaveBalances
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeCode == request.EmployeeCode &&
                        x.LeaveType == request.LeaveType &&
                        x.LeaveYear == request.StartDate.Year);

                if (balance == null)
                    return BadRequest("Employee or leave type not found.");

                if (request.RequestedDays > balance.AvailableToRequest)
                    return BadRequest($"Insufficient leave balance. Available to request: {balance.AvailableToRequest}");

                var leaveRequest = new LeaveUtilizationRequest
                {
                    EmployeeCode = request.EmployeeCode,
                    LeaveType = request.LeaveType,
                    LeaveYear = request.StartDate.Year,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    DaysRequested = request.RequestedDays,
                    Reason = request.Reason,
                    Status = "Pending",
                    RequestDate = DateTime.Now
                };

                _context.LeaveUtilizationRequests.Add(leaveRequest);
                await _context.SaveChangesAsync();

                var relationship = await _sageContext.EmployeeSupervisors
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.EmployeeCode == employeeCode);

                string? notificationWarning = null;

                try
                {
                    await _emailNotificationService.SendLeaveRequestSubmittedAsync(
                        leaveRequest,
                        relationship?.EmployeeName ?? GetCurrentFullName(),
                        relationship?.EmployeeEmail,
                        relationship?.SupervisorName,
                        relationship?.SupervisorEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Leave request {RequestId} was created, but the submission email could not be sent.", leaveRequest.UtilizationRequestID);
                    notificationWarning = "Leave request saved successfully, but the notification email could not be sent.";
                }

                return Ok(ToLeaveRequestResponse(leaveRequest, notificationWarning));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating leave request.");
                return StatusCode(500, "An error occurred while creating the leave request.");
            }
        }

        [Authorize(Roles = "Supervisor,Admin")]
        [HttpPut("requests/{id}/approve")]
        public Task<IActionResult> ApproveRequest(int id, [FromBody] UpdateLeaveStatusRequest? updateRequest = null)
        {
            return UpdateRequestStatus(id, "Approved", updateRequest);
        }

        [Authorize(Roles = "Supervisor,Admin")]
        [HttpPut("requests/{id}/reject")]
        public Task<IActionResult> RejectRequest(int id, [FromBody] UpdateLeaveStatusRequest? updateRequest = null)
        {
            return UpdateRequestStatus(id, "Rejected", updateRequest);
        }

        private async Task<IActionResult> UpdateRequestStatus(int id, string status, UpdateLeaveStatusRequest? updateRequest)
        {
            try
            {
                var request = await _context.LeaveUtilizationRequests
                    .FirstOrDefaultAsync(x => x.UtilizationRequestID == id);

                if (request == null)
                    return NotFound($"Request {id} not found.");

                if (!await CanSupervisorManageEmployeeAsync(request.EmployeeCode))
                {
                    return Forbid();
                }

                if (!string.Equals(request.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Only pending requests can be updated.");
                }

                request.Status = status;
                await _context.SaveChangesAsync();

                var relationship = await _sageContext.EmployeeSupervisors
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.EmployeeCode == request.EmployeeCode);

                string? notificationWarning = null;

                try
                {
                    await _emailNotificationService.SendLeaveRequestDecisionAsync(
                        request,
                        relationship?.EmployeeName ?? request.EmployeeCode,
                        relationship?.EmployeeEmail,
                        relationship?.SupervisorName ?? GetCurrentFullName(),
                        relationship?.SupervisorEmail,
                        updateRequest?.Reason);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Leave request {RequestId} was updated to {Status}, but the decision email could not be sent.", id, status);
                    notificationWarning = $"Request {status.ToLowerInvariant()} successfully, but the notification email could not be sent.";
                }

                return Ok(ToLeaveRequestResponse(request, notificationWarning));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating request {RequestId} to {Status}.", id, status);
                return StatusCode(500, "An error occurred while updating the leave request.");
            }
        }

        private string GetCurrentEmployeeCode()
        {
            return User.FindFirstValue("employee_code") ?? string.Empty;
        }

        private string GetCurrentFullName()
        {
            return User.FindFirstValue("full_name") ?? GetCurrentEmployeeCode();
        }

        private bool IsAdmin()
        {
            return User.IsInRole("Admin");
        }

        private bool CanAccessSupervisor(string supervisorEmployeeCode)
        {
            return IsAdmin() || string.Equals(GetCurrentEmployeeCode(), supervisorEmployeeCode, StringComparison.OrdinalIgnoreCase);
        }

        private async Task<bool> CanAccessEmployeeAsync(string employeeCode)
        {
            if (IsAdmin() || string.Equals(GetCurrentEmployeeCode(), employeeCode, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!User.IsInRole("Supervisor"))
            {
                return false;
            }

            return await _sageContext.EmployeeSupervisors
                .AsNoTracking()
                .AnyAsync(x =>
                    x.EmployeeCode == employeeCode &&
                    x.SupervisorEmployeeCode == GetCurrentEmployeeCode());
        }

        private async Task<bool> CanSupervisorManageEmployeeAsync(string employeeCode)
        {
            if (IsAdmin())
            {
                return true;
            }

            return await _sageContext.EmployeeSupervisors
                .AsNoTracking()
                .AnyAsync(x =>
                    x.EmployeeCode == employeeCode &&
                    x.SupervisorEmployeeCode == GetCurrentEmployeeCode());
        }

        private static object ToLeaveRequestResponse(LeaveUtilizationRequest request, string? notificationWarning = null)
        {
            return new
            {
                request.UtilizationRequestID,
                request.EmployeeCode,
                request.LeaveType,
                request.LeaveYear,
                request.StartDate,
                request.EndDate,
                request.DaysRequested,
                request.Reason,
                request.Status,
                request.RequestDate,
                NotificationWarning = notificationWarning
            };
        }
    }
}
