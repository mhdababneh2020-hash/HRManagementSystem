using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    public class LeaveRequestServiceTests
    {
        private static CreateLeaveRequestDto ValidDto(int startOffsetDays = 10, int days = 5) => new()
        {
            StartDate = DateTime.UtcNow.Date.AddDays(startOffsetDays),
            EndDate = DateTime.UtcNow.Date.AddDays(startOffsetDays + days),
            Reason = "Family vacation"
        };

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenEmployeeDoesNotExist()
        {
            using var context = TestHelpers.CreateContext();
            var service = new LeaveRequestService(context);

            var (result, error) = await service.CreateAsync(999, ValidDto());

            Assert.Null(result);
            Assert.Contains("does not exist", error);
        }

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenEndDateBeforeStartDate()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);

            var (result, error) = await service.CreateAsync(employee.Id, new CreateLeaveRequestDto
            {
                StartDate = DateTime.UtcNow.Date.AddDays(10),
                EndDate = DateTime.UtcNow.Date.AddDays(5),
                Reason = "Backwards dates"
            });

            Assert.Null(result);
            Assert.Contains("EndDate", error);
        }

        [Fact]
        public async Task CreateAsync_CreatesPendingRequest_WhenValid()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);

            var (result, error) = await service.CreateAsync(employee.Id, ValidDto());

            Assert.Null(error);
            Assert.NotNull(result);
            Assert.Equal(LeaveStatus.Pending, result.Status);
            Assert.Equal(employee.Id, result.EmployeeId);
            Assert.Equal("Ahmad Khalil", result.EmployeeName);
            Assert.Equal(1, await context.LeaveRequests.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenPeriodOverlapsExistingRequest()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 10, days: 5));

            // Starts inside the existing 10-15 window
            var (result, error) = await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 13, days: 5));

            Assert.Null(result);
            Assert.Contains("overlapping", error);
        }

        [Fact]
        public async Task CreateAsync_Succeeds_WhenOverlappingRequestWasRejected()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            var (first, _) = await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 10, days: 5));
            await service.RejectAsync(first!.Id);

            var (result, error) = await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 10, days: 5));

            Assert.Null(error);
            Assert.NotNull(result);
        }

        [Fact]
        public async Task CreateAsync_Succeeds_WhenOverlapBelongsToAnotherEmployee()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var other = await TestHelpers.SeedEmployee(context, email: "sara@hrms.local");
            var service = new LeaveRequestService(context);
            await service.CreateAsync(other.Id, ValidDto(startOffsetDays: 10, days: 5));

            var (result, error) = await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 10, days: 5));

            Assert.Null(error);
            Assert.NotNull(result);
        }

        [Fact]
        public async Task ApproveAsync_ApprovesPendingRequest()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            var (created, _) = await service.CreateAsync(employee.Id, ValidDto());

            var (result, error) = await service.ApproveAsync(created!.Id);

            Assert.Null(error);
            Assert.Equal(LeaveStatus.Approved, result!.Status);
            var stored = await context.LeaveRequests.FindAsync(created.Id);
            Assert.Equal(LeaveStatus.Approved, stored!.Status);
        }

        [Fact]
        public async Task ApproveAsync_ReturnsError_WhenRequestNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var service = new LeaveRequestService(context);

            var (result, error) = await service.ApproveAsync(999);

            Assert.Null(result);
            Assert.Contains("does not exist", error);
        }

        [Fact]
        public async Task ApproveAsync_ReturnsError_WhenRequestAlreadyApproved()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            var (created, _) = await service.CreateAsync(employee.Id, ValidDto());
            await service.ApproveAsync(created!.Id);

            var (result, error) = await service.ApproveAsync(created.Id);

            Assert.Null(result);
            Assert.Contains("Only pending requests", error);
        }

        [Fact]
        public async Task RejectAsync_RejectsPendingRequest()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            var (created, _) = await service.CreateAsync(employee.Id, ValidDto());

            var (result, error) = await service.RejectAsync(created!.Id);

            Assert.Null(error);
            Assert.Equal(LeaveStatus.Rejected, result!.Status);
        }

        [Fact]
        public async Task RejectAsync_ReturnsError_WhenRequestAlreadyRejected()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new LeaveRequestService(context);
            var (created, _) = await service.CreateAsync(employee.Id, ValidDto());
            await service.RejectAsync(created!.Id);

            var (result, error) = await service.RejectAsync(created.Id);

            Assert.Null(result);
            Assert.Contains("Only pending requests", error);
        }

        [Fact]
        public async Task GetByEmployeeAsync_ReturnsOnlyOwnRequests()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var other = await TestHelpers.SeedEmployee(context, email: "sara@hrms.local");
            var service = new LeaveRequestService(context);
            await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 10));
            await service.CreateAsync(employee.Id, ValidDto(startOffsetDays: 30));
            await service.CreateAsync(other.Id, ValidDto(startOffsetDays: 10));

            var result = await service.GetByEmployeeAsync(employee.Id);

            Assert.Equal(2, result.Count);
            Assert.All(result, r => Assert.Equal(employee.Id, r.EmployeeId));
        }
    }
}
