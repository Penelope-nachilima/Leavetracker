using System.Security.Claims;
using LeaveTracker.Api.Data;
using LeaveTracker.Api.Models;
using LeaveTracker.Api.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly LeaveTrackerContext _context;
        private readonly IPasswordHasher<AppUser> _passwordHasher;

        public AuthController(LeaveTrackerContext context, IPasswordHasher<AppUser> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpPost("setup-password")]
        public async Task<IActionResult> SetupPassword([FromBody] SetupPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.EmployeeCode) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Username, employee code, and password are required.");
            }

            if (request.Password != request.ConfirmPassword)
            {
                return BadRequest("Password confirmation does not match.");
            }

            var user = await _context.AppUsers
                .FirstOrDefaultAsync(x =>
                    x.IsActive &&
                    x.Username == request.Username &&
                    x.EmployeeCode == request.EmployeeCode);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            if (!string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                return BadRequest("Password has already been set for this account.");
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _context.SaveChangesAsync();

            await SignInAsync(user);
            return Ok(ToResponse(user));
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Username and password are required.");
            }

            var user = await _context.AppUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.IsActive &&
                    (x.Username == request.Username || x.EmployeeCode == request.Username));

            if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                return Unauthorized("Invalid username or password.");
            }

            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Invalid username or password.");
            }

            await SignInAsync(user);
            return Ok(ToResponse(user));
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            var appUserIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var appUserId = int.TryParse(appUserIdValue, out var parsedId) ? parsedId : 0;

            return Ok(new AuthUserResponse
            {
                AppUserId = appUserId,
                Username = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                FullName = User.FindFirstValue("full_name") ?? string.Empty,
                EmployeeCode = User.FindFirstValue("employee_code") ?? string.Empty,
                RoleName = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
                SupervisorEmployeeCode = User.FindFirstValue("supervisor_employee_code"),
                SectionName = User.FindFirstValue("section_name")
            });
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok();
        }

        private async Task SignInAsync(AppUser user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.AppUserID.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.RoleName),
                new("employee_code", user.EmployeeCode),
                new("full_name", user.FullName)
            };

            if (!string.IsNullOrWhiteSpace(user.SupervisorEmployeeCode))
            {
                claims.Add(new Claim("supervisor_employee_code", user.SupervisorEmployeeCode));
            }

            if (!string.IsNullOrWhiteSpace(user.SectionName))
            {
                claims.Add(new Claim("section_name", user.SectionName));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false,
                    AllowRefresh = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                });
        }

        private static AuthUserResponse ToResponse(AppUser user)
        {
            return new AuthUserResponse
            {
                AppUserId = user.AppUserID,
                Username = user.Username,
                FullName = user.FullName,
                EmployeeCode = user.EmployeeCode,
                RoleName = user.RoleName,
                SupervisorEmployeeCode = user.SupervisorEmployeeCode,
                SectionName = user.SectionName
            };
        }
    }
}
