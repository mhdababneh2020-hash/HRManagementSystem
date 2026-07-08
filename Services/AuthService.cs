using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HRManagementSystem.Data;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;

namespace HRManagementSystem.Services
{
    public class AuthService : IAuthService
    {
        public const string EmployeeIdClaim = "employeeId";

        // Shared by every identity/token failure so the endpoint cannot be used
        // to probe which employee ids exist or are already registered
        public const string InvalidRegistrationMessage =
            "Registration details are invalid or the invitation has expired";

        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public AuthService(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public async Task<string?> RegisterAsync(RegisterDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return "Username already exists";

            var employee = await _context.Employees.FindAsync(dto.EmployeeId);
            if (employee == null)
                return InvalidRegistrationMessage;

            // Defense in depth: the registration email must match the employee record
            if (!string.Equals(dto.Email, employee.Email, StringComparison.OrdinalIgnoreCase))
                return InvalidRegistrationMessage;

            if (await _context.Users.AnyAsync(u => u.EmployeeId == dto.EmployeeId))
                return InvalidRegistrationMessage;

            if (employee.InvitationTokenHash == null ||
                employee.InvitationExpiresAtUtc == null ||
                employee.InvitationExpiresAtUtc < DateTime.UtcNow ||
                !InvitationTokens.Matches(dto.InvitationToken, employee.InvitationTokenHash))
                return InvalidRegistrationMessage;

            // Public registration only ever creates Employee-role accounts;
            // the Admin account is seeded at startup
            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = Roles.Employee,
                EmployeeId = dto.EmployeeId
            };

            // Single-use: consume the invitation in the same save as the new account
            employee.InvitationTokenHash = null;
            employee.InvitationExpiresAtUtc = null;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return null;

            return new AuthResponseDto
            {
                Token = GenerateToken(user),
                Username = user.Username,
                Role = user.Role,
                EmployeeId = user.EmployeeId
            };
        }

        private string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role)
            };

            if (user.EmployeeId.HasValue)
                claims.Add(new Claim(EmployeeIdClaim, user.EmployeeId.Value.ToString()));

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(24),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
