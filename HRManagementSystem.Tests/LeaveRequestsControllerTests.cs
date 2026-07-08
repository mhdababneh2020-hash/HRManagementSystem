using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using HRManagementSystem.Controllers;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    // Controller tests use a mocked service — no database involved.
    // The ClaimsPrincipal is faked to simulate Admin and Employee callers.
    public class LeaveRequestsControllerTests
    {
        private readonly Mock<ILeaveRequestService> _serviceMock;
        private readonly LeaveRequestsController _controller;

        public LeaveRequestsControllerTests()
        {
            _serviceMock = new Mock<ILeaveRequestService>();
            _controller = new LeaveRequestsController(_serviceMock.Object);
        }

        private void SetCaller(string role, int? employeeId = null)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "1"),
                new(ClaimTypes.Name, "testuser"),
                new(ClaimTypes.Role, role)
            };
            if (employeeId.HasValue)
                claims.Add(new Claim(AuthService.EmployeeIdClaim, employeeId.Value.ToString()));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
                }
            };
        }

        [Fact]
        public async Task GetLeaveRequest_ReturnsForbid_WhenEmployeeViewsSomeoneElsesRequest()
        {
            SetCaller(Roles.Employee, employeeId: 1);
            _serviceMock.Setup(s => s.GetByIdAsync(5))
                        .ReturnsAsync(new LeaveRequestDto { Id = 5, EmployeeId = 2 });

            var result = await _controller.GetLeaveRequest(5);

            Assert.IsType<ForbidResult>(result.Result);
        }

        [Fact]
        public async Task GetLeaveRequest_ReturnsRequest_WhenEmployeeViewsOwnRequest()
        {
            SetCaller(Roles.Employee, employeeId: 1);
            _serviceMock.Setup(s => s.GetByIdAsync(5))
                        .ReturnsAsync(new LeaveRequestDto { Id = 5, EmployeeId = 1 });

            var result = await _controller.GetLeaveRequest(5);

            Assert.Equal(5, result.Value!.Id);
        }

        [Fact]
        public async Task GetLeaveRequest_ReturnsRequest_WhenAdminViewsAnyRequest()
        {
            SetCaller(Roles.Admin);
            _serviceMock.Setup(s => s.GetByIdAsync(5))
                        .ReturnsAsync(new LeaveRequestDto { Id = 5, EmployeeId = 2 });

            var result = await _controller.GetLeaveRequest(5);

            Assert.Equal(5, result.Value!.Id);
        }

        [Fact]
        public async Task CreateLeaveRequest_UsesEmployeeIdFromToken_NotFromBody()
        {
            SetCaller(Roles.Employee, employeeId: 7);
            _serviceMock.Setup(s => s.CreateAsync(7, It.IsAny<CreateLeaveRequestDto>()))
                        .ReturnsAsync((new LeaveRequestDto { Id = 1, EmployeeId = 7 }, null));

            var result = await _controller.CreateLeaveRequest(new CreateLeaveRequestDto
            {
                StartDate = DateTime.UtcNow.Date.AddDays(5),
                EndDate = DateTime.UtcNow.Date.AddDays(8),
                Reason = "Trip"
            });

            Assert.IsType<CreatedAtActionResult>(result.Result);
            _serviceMock.Verify(s => s.CreateAsync(7, It.IsAny<CreateLeaveRequestDto>()), Times.Once);
        }

        [Fact]
        public async Task CreateLeaveRequest_ReturnsBadRequest_WhenCallerHasNoEmployeeLink()
        {
            // e.g. the seeded admin account, which has no employee record
            SetCaller(Roles.Admin);

            var result = await _controller.CreateLeaveRequest(new CreateLeaveRequestDto
            {
                StartDate = DateTime.UtcNow.Date.AddDays(5),
                EndDate = DateTime.UtcNow.Date.AddDays(8),
                Reason = "Trip"
            });

            Assert.IsType<BadRequestObjectResult>(result.Result);
            _serviceMock.Verify(s => s.CreateAsync(It.IsAny<int>(), It.IsAny<CreateLeaveRequestDto>()), Times.Never);
        }

        [Fact]
        public async Task GetMyLeaveRequests_ReturnsOnlyCallersRequests()
        {
            SetCaller(Roles.Employee, employeeId: 3);
            _serviceMock.Setup(s => s.GetByEmployeeAsync(3))
                        .ReturnsAsync(new List<LeaveRequestDto> { new() { Id = 1, EmployeeId = 3 } });

            var result = await _controller.GetMyLeaveRequests();

            var list = Assert.IsAssignableFrom<IEnumerable<LeaveRequestDto>>(result.Value);
            Assert.Single(list);
            _serviceMock.Verify(s => s.GetByEmployeeAsync(3), Times.Once);
        }

        [Fact]
        public async Task ApproveLeaveRequest_ReturnsBadRequest_WhenAlreadyDecided()
        {
            SetCaller(Roles.Admin);
            _serviceMock.Setup(s => s.ApproveAsync(5))
                        .ReturnsAsync((null, "Only pending requests can be approved; this one is already Approved"));

            var result = await _controller.ApproveLeaveRequest(5);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task ApproveLeaveRequest_ReturnsNotFound_WhenRequestMissing()
        {
            SetCaller(Roles.Admin);
            _serviceMock.Setup(s => s.ApproveAsync(999))
                        .ReturnsAsync((null, "Leave request with id 999 does not exist"));

            var result = await _controller.ApproveLeaveRequest(999);

            Assert.IsType<NotFoundObjectResult>(result.Result);
        }
    }
}
