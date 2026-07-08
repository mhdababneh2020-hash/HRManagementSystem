using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using HRManagementSystem.Data;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    public class AuthServiceTests
    {
        private static IConfiguration CreateConfig() => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-that-is-long-enough-123456",
                ["Jwt:Issuer"] = "HRManagementSystem",
                ["Jwt:Audience"] = "HRManagementSystem"
            })
            .Build();

        private static AuthService CreateService(AppDbContext context)
            => new(context, CreateConfig());

        // Email must match the seeded employee's email (ahmad@hrms.local)
        private static RegisterDto ValidRegistration(int employeeId, string token) => new()
        {
            Username = "ahmad",
            Email = "ahmad@hrms.local",
            Password = "Secret123!",
            EmployeeId = employeeId,
            InvitationToken = token
        };

        [Fact]
        public async Task RegisterAsync_AlwaysAssignsEmployeeRole()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);

            var error = await service.RegisterAsync(ValidRegistration(employee.Id, token));

            Assert.Null(error);
            var user = context.Users.Single();
            Assert.Equal(Roles.Employee, user.Role);
            Assert.Equal(employee.Id, user.EmployeeId);
        }

        [Fact]
        public async Task RegisterAsync_ClearsInvitation_AfterSuccessfulRegistration()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);

            var error = await service.RegisterAsync(ValidRegistration(employee.Id, token));

            Assert.Null(error);
            var stored = await context.Employees.FindAsync(employee.Id);
            Assert.Null(stored!.InvitationTokenHash);
            Assert.Null(stored.InvitationExpiresAtUtc);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsError_WhenUsernameTaken()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);
            await service.RegisterAsync(ValidRegistration(employee.Id, token));

            var other = await TestHelpers.SeedEmployee(context, email: "sara@hrms.local");
            var otherToken = await TestHelpers.SeedInvitation(context, other);
            var second = ValidRegistration(other.Id, otherToken);
            second.Email = "sara@hrms.local";
            var error = await service.RegisterAsync(second);

            Assert.Equal("Username already exists", error);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenEmployeeDoesNotExist()
        {
            using var context = TestHelpers.CreateContext();
            var service = CreateService(context);

            var error = await service.RegisterAsync(ValidRegistration(999, InvitationTokens.Generate()));

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenNoInvitationExists()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = CreateService(context);

            var error = await service.RegisterAsync(ValidRegistration(employee.Id, InvitationTokens.Generate()));

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenTokenIsWrong()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);

            var error = await service.RegisterAsync(
                ValidRegistration(employee.Id, InvitationTokens.Generate()));

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
            Assert.Empty(context.Users);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenTokenIsExpired()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(
                context, employee, expiresAtUtc: DateTime.UtcNow.AddMinutes(-1));
            var service = CreateService(context);

            var error = await service.RegisterAsync(ValidRegistration(employee.Id, token));

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
            Assert.Empty(context.Users);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenEmailDoesNotMatchEmployee()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);

            var dto = ValidRegistration(employee.Id, token);
            dto.Email = "someone-else@hrms.local";
            var error = await service.RegisterAsync(dto);

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
            Assert.Empty(context.Users);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenTokenIsReused()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);
            await service.RegisterAsync(ValidRegistration(employee.Id, token));

            var second = ValidRegistration(employee.Id, token);
            second.Username = "ahmad2";
            var error = await service.RegisterAsync(second);

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
            Assert.Single(context.Users);
        }

        [Fact]
        public async Task RegisterAsync_ReturnsGenericError_WhenEmployeeAlreadyHasAccount()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);
            await service.RegisterAsync(ValidRegistration(employee.Id, token));

            // Even with a fresh invitation, a second account for the same employee fails
            var newToken = await TestHelpers.SeedInvitation(context, employee);
            var second = ValidRegistration(employee.Id, newToken);
            second.Username = "ahmad2";
            var error = await service.RegisterAsync(second);

            Assert.Equal(AuthService.InvalidRegistrationMessage, error);
        }

        [Fact]
        public async Task LoginAsync_ReturnsNull_WhenPasswordWrong()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);
            await service.RegisterAsync(ValidRegistration(employee.Id, token));

            var result = await service.LoginAsync(new LoginDto { Username = "ahmad", Password = "wrong" });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_ReturnsNull_WhenUserUnknown()
        {
            using var context = TestHelpers.CreateContext();
            var service = CreateService(context);

            var result = await service.LoginAsync(new LoginDto { Username = "ghost", Password = "x" });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_IssuesTokenWithRoleAndEmployeeIdClaims()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var token = await TestHelpers.SeedInvitation(context, employee);
            var service = CreateService(context);
            await service.RegisterAsync(ValidRegistration(employee.Id, token));

            var result = await service.LoginAsync(new LoginDto { Username = "ahmad", Password = "Secret123!" });

            Assert.NotNull(result);
            Assert.Equal(Roles.Employee, result.Role);
            Assert.Equal(employee.Id, result.EmployeeId);

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
            Assert.Contains(jwt.Claims, c =>
                (c.Type == ClaimTypes.Role || c.Type == "role") && c.Value == Roles.Employee);
            Assert.Contains(jwt.Claims, c =>
                c.Type == AuthService.EmployeeIdClaim && c.Value == employee.Id.ToString());
        }
    }
}
