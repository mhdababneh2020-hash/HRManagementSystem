namespace HRManagementSystem.Models
{
    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public DateTime HireDate { get; set; }

        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        // Registration invitation: only the SHA-256 hash of the one-time token is
        // stored; both fields are cleared when the invitation is consumed
        public string? InvitationTokenHash { get; set; }
        public DateTime? InvitationExpiresAtUtc { get; set; }

        public List<LeaveRequest> LeaveRequests { get; set; } = new();
    }
}
