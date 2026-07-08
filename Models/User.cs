namespace HRManagementSystem.Models
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Employee = "Employee";
    }

    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = Roles.Employee;

        // Employee-role users are linked to their employee record; the seeded admin is not
        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }
    }
}
