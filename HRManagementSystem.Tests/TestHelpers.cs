using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Data;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    public static class TestHelpers
    {
        // Each test gets its own isolated in-memory database
        public static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        public static async Task<Employee> SeedEmployee(AppDbContext context, string email = "ahmad@hrms.local")
        {
            var department = new Department { Name = $"Engineering-{Guid.NewGuid():N}" };
            var employee = new Employee
            {
                FullName = "Ahmad Khalil",
                Email = email,
                Position = "Software Engineer",
                Department = department,
                HireDate = new DateTime(2024, 1, 15)
            };
            context.Employees.Add(employee);
            await context.SaveChangesAsync();
            return employee;
        }

        // Stamps a registration invitation directly onto the employee record and
        // returns the plaintext token, bypassing EmployeeService.InviteAsync so
        // auth tests do not depend on it
        public static async Task<string> SeedInvitation(
            AppDbContext context, Employee employee, DateTime? expiresAtUtc = null)
        {
            var token = InvitationTokens.Generate();
            employee.InvitationTokenHash = InvitationTokens.Hash(token);
            employee.InvitationExpiresAtUtc = expiresAtUtc ?? DateTime.UtcNow.AddDays(7);
            await context.SaveChangesAsync();
            return token;
        }
    }
}
