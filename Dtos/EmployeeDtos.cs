using System.ComponentModel.DataAnnotations;

namespace HRManagementSystem.Dtos
{
    public class EmployeeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public DateTime HireDate { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
    }

    public class CreateEmployeeDto
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Position { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "A valid DepartmentId is required")]
        public int DepartmentId { get; set; }

        [Required]
        public DateTime HireDate { get; set; }
    }

    // The plaintext token is returned exactly once in this response;
    // only its hash is stored in the database
    public class InvitationDto
    {
        public int EmployeeId { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class UpdateEmployeeDto
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Position { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "A valid DepartmentId is required")]
        public int DepartmentId { get; set; }

        [Required]
        public DateTime HireDate { get; set; }
    }
}
