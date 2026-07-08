using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using HRManagementSystem.Controllers;
using HRManagementSystem.Models;

namespace HRManagementSystem.Tests
{
    // These tests pin the security contract: which endpoints demand the Admin
    // role and which merely require authentication. If someone removes or
    // weakens an [Authorize] attribute, these fail.
    public class RoleAuthorizationTests
    {
        [Theory]
        [InlineData(typeof(DepartmentsController), nameof(DepartmentsController.CreateDepartment))]
        [InlineData(typeof(DepartmentsController), nameof(DepartmentsController.UpdateDepartment))]
        [InlineData(typeof(DepartmentsController), nameof(DepartmentsController.DeleteDepartment))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.GetEmployees))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.CreateEmployee))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.UpdateEmployee))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.DeleteEmployee))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.InviteEmployee))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.GetLeaveRequests))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.ApproveLeaveRequest))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.RejectLeaveRequest))]
        public void AdminOnlyEndpoints_RequireAdminRole(Type controller, string action)
        {
            var attribute = controller.GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(Roles.Admin, attribute.Roles);
        }

        [Theory]
        [InlineData(typeof(DepartmentsController), nameof(DepartmentsController.GetDepartments))]
        [InlineData(typeof(DepartmentsController), nameof(DepartmentsController.GetDepartment))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.GetMyProfile))]
        [InlineData(typeof(EmployeesController), nameof(EmployeesController.GetEmployee))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.GetMyLeaveRequests))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.GetLeaveRequest))]
        [InlineData(typeof(LeaveRequestsController), nameof(LeaveRequestsController.CreateLeaveRequest))]
        public void AuthenticatedEndpoints_RequireLogin(Type controller, string action)
        {
            var attribute = controller.GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(attribute);
        }

        [Theory]
        [InlineData(typeof(AuthController), nameof(AuthController.Register))]
        [InlineData(typeof(AuthController), nameof(AuthController.Login))]
        public void AuthEndpoints_ArePublic(Type controller, string action)
        {
            var attribute = controller.GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

            Assert.Null(attribute);
        }
    }
}
