using System.ComponentModel.DataAnnotations;

namespace HRManagementSystem.Dtos
{
    // Public registration always creates an Employee-role account tied to an
    // existing employee record; the Admin account is seeded at startup.
    public class RegisterDto
    {
        [Required]
        [MinLength(3)]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "A valid EmployeeId is required")]
        public int EmployeeId { get; set; }

        // One-time token issued by an Admin via POST api/employees/{id}/invite
        [Required]
        public string InvitationToken { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int? EmployeeId { get; set; }
    }
}
