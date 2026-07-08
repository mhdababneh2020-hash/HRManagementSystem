using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Tests
{
    public class DepartmentServiceTests
    {
        [Fact]
        public async Task CreateAsync_CreatesDepartment()
        {
            using var context = TestHelpers.CreateContext();
            var service = new DepartmentService(context);

            var (result, error) = await service.CreateAsync(new CreateDepartmentDto { Name = "HR" });

            Assert.Null(error);
            Assert.Equal("HR", result!.Name);
            Assert.Single(context.Departments);
        }

        [Fact]
        public async Task CreateAsync_ReturnsError_WhenNameAlreadyExists()
        {
            using var context = TestHelpers.CreateContext();
            var service = new DepartmentService(context);
            await service.CreateAsync(new CreateDepartmentDto { Name = "HR" });

            var (result, error) = await service.CreateAsync(new CreateDepartmentDto { Name = "HR" });

            Assert.Null(result);
            Assert.Contains("already exists", error);
        }

        [Fact]
        public async Task UpdateAsync_ReturnsError_WhenDepartmentNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var service = new DepartmentService(context);

            var (result, error) = await service.UpdateAsync(999, new UpdateDepartmentDto { Name = "HR" });

            Assert.Null(result);
            Assert.Contains("does not exist", error);
        }

        [Fact]
        public async Task DeleteAsync_ReturnsError_WhenDepartmentHasEmployees()
        {
            using var context = TestHelpers.CreateContext();
            var employee = await TestHelpers.SeedEmployee(context);
            var service = new DepartmentService(context);

            var (deleted, error) = await service.DeleteAsync(employee.DepartmentId);

            Assert.False(deleted);
            Assert.Contains("still has employees", error);
            Assert.Single(context.Departments);
        }

        [Fact]
        public async Task DeleteAsync_RemovesEmptyDepartment()
        {
            using var context = TestHelpers.CreateContext();
            context.Departments.Add(new Department { Name = "Empty" });
            await context.SaveChangesAsync();
            var department = context.Departments.Single();
            var service = new DepartmentService(context);

            var (deleted, error) = await service.DeleteAsync(department.Id);

            Assert.True(deleted);
            Assert.Null(error);
            Assert.Empty(context.Departments);
        }
    }
}
