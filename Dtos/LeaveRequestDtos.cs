using System.ComponentModel.DataAnnotations;
using HRManagementSystem.Models;

namespace HRManagementSystem.Dtos
{
    public class LeaveRequestDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public LeaveStatus Status { get; set; }
    }

    // EmployeeId comes from the caller's JWT, Status always starts as Pending
    public class CreateLeaveRequestDto : IValidatableObject
    {
        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate < StartDate)
                yield return new ValidationResult(
                    "EndDate must be on or after StartDate",
                    new[] { nameof(EndDate) });
        }
    }
}
