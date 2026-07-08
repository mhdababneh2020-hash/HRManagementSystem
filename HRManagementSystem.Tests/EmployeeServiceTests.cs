using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    public class EmployeeServiceTests
    {
        private static CreateEmployeeDto ValidDto(int departmentId, string email = "new@hrms.local") => new()
        {
            FullName = "Sara Odeh",
            Email = email,
            Position = "HR Specialist",
            DepartmentId = departmentId,
            HireDate = new DateTime(2025, 3, 1)
        };

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenDepartmentDoesNotExist()
        {
            using var context = TestHelpers.CreateContext();
            var service = new EmployeeService(context);

            var (result, error) = await service.CreateAsync(ValidDto(999));

            Assert.Null(result);
            Assert.Contains("does not exist", error);
        }

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenEmailAlreadyUsed()
        {
            using var context = TestHelpers.CreateContext();
            var existing = await TestHelpers.SeedEmployee(context);
            var service = new EmployeeService(context);

            var (result, error) = await service.CreateAsync(ValidDto(existing.DepartmentId, email: existing.Email));

            Assert.Null(result);
            Assert.Contains("already exists", error);
        }

        [Fact]
        public async Task CreateAsync_SavesEmployee_WhenValid()
        {
            using var context = TestHelpers.CreateContext();
            var department = new Department { Name = "People Ops" };
            context.Departments.Add(department);
            await context.SaveChangesAsync();
            var service = new EmployeeService(context);

            var (result, error) = await service.CreateAsync(ValidDto(department.Id));

            Assert.Null(error);
            Assert.Equal("Sara Odeh", result!.FullName);
            Assert.Equal("People Ops", result.DepartmentName);
            Assert.Equal(1, await context.Employees.CountAsync());
        }

        [Fact]
        public async Task UpdateAsync_ReturnsError_WhenNewDepartmentDoesNotExist()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new EmployeeService(context);

            var dto = new UpdateEmployeeDto
            {
                FullName = employee.FullName,
                Email = employee.Email,
                Position = employee.Position,
                DepartmentId = 999,
                HireDate = employee.HireDate
            };
            var (result, error) = await service.UpdateAsync(employee.Id, dto);

            Assert.Null(result);
            Assert.Contains("Department with id 999", error);
        }

        [Fact]
        public async Task UpdateAsync_UpdatesFields_WhenValid()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new EmployeeService(context);

            var dto = new UpdateEmployeeDto
            {
                FullName = "Ahmad K. Khalil",
                Email = employee.Email,
                Position = "Senior Software Engineer",
                DepartmentId = employee.DepartmentId,
                HireDate = employee.HireDate
            };
            var (result, error) = await service.UpdateAsync(employee.Id, dto);

            Assert.Null(error);
            Assert.Equal("Senior Software Engineer", result!.Position);
            var stored = await context.Employees.FindAsync(employee.Id);
            Assert.Equal("Ahmad K. Khalil", stored!.FullName);
        }

        [Fact]
        public async Task InviteAsync_ReturnsError_WhenEmployeeNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var service = new EmployeeService(context);

            var (result, error) = await service.InviteAsync(999);

            Assert.Null(result);
            Assert.Contains("does not exist", error);
        }

        [Fact]
        public async Task InviteAsync_ReturnsError_AndStoresNoToken_WhenEmployeeAlreadyRegistered()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            context.Users.Add(new User
            {
                Username = "ahmad",
                Email = employee.Email,
                PasswordHash = "irrelevant",
                Role = Roles.Employee,
                EmployeeId = employee.Id
            });
            await context.SaveChangesAsync();
            var service = new EmployeeService(context);

            var (result, error) = await service.InviteAsync(employee.Id);

            Assert.Null(result);
            Assert.Equal("This employee already has a user account", error);
            var stored = await context.Employees.FindAsync(employee.Id);
            Assert.Null(stored!.InvitationTokenHash);
            Assert.Null(stored.InvitationExpiresAtUtc);
        }

        [Fact]
        public async Task InviteAsync_StoresOnlyHash_AndSetsExpiry()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new EmployeeService(context);

            var (result, error) = await service.InviteAsync(employee.Id);

            Assert.Null(error);
            Assert.NotNull(result);
            var stored = await context.Employees.FindAsync(employee.Id);

            // The plaintext token is never persisted — only its hash
            Assert.NotNull(stored!.InvitationTokenHash);
            Assert.NotEqual(result.Token, stored.InvitationTokenHash);
            Assert.Equal(InvitationTokens.Hash(result.Token), stored.InvitationTokenHash);

            Assert.NotNull(stored.InvitationExpiresAtUtc);
            var expectedExpiry = DateTime.UtcNow.AddDays(EmployeeService.InvitationValidDays);
            Assert.InRange(stored.InvitationExpiresAtUtc.Value,
                expectedExpiry.AddMinutes(-1), expectedExpiry.AddMinutes(1));
            Assert.Equal(stored.InvitationExpiresAtUtc, result.ExpiresAtUtc);
        }

        [Fact]
        public async Task InviteAsync_ReplacesPreviousToken()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new EmployeeService(context);
            var (first, _) = await service.InviteAsync(employee.Id);

            var (second, _) = await service.InviteAsync(employee.Id);

            var stored = await context.Employees.FindAsync(employee.Id);
            Assert.NotEqual(first!.Token, second!.Token);
            Assert.False(InvitationTokens.Matches(first.Token, stored!.InvitationTokenHash!));
            Assert.True(InvitationTokens.Matches(second.Token, stored.InvitationTokenHash!));
        }

        [Fact]
        public async Task DeleteAsync_ReturnsFalse_WhenEmployeeNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var service = new EmployeeService(context);

            Assert.False(await service.DeleteAsync(999));
        }

        [Fact]
        public async Task DeleteAsync_RemovesEmployeeAndTheirLeaveRequests()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            context.LeaveRequests.Add(new LeaveRequest
            {
                EmployeeId = employee.Id,
                StartDate = DateTime.UtcNow.Date.AddDays(3),
                EndDate = DateTime.UtcNow.Date.AddDays(5),
                Reason = "Trip"
            });
            await context.SaveChangesAsync();
            var service = new EmployeeService(context);

            var deleted = await service.DeleteAsync(employee.Id);

            Assert.True(deleted);
            Assert.Equal(0, await context.Employees.CountAsync());
            Assert.Equal(0, await context.LeaveRequests.CountAsync());
        }
    }
}
