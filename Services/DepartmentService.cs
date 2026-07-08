using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Data;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;

namespace HRManagementSystem.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly AppDbContext _context;

        public DepartmentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<DepartmentDto>> GetAllAsync()
        {
            return await _context.Departments
                .Select(d => new DepartmentDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    EmployeeCount = d.Employees.Count
                })
                .ToListAsync();
        }

        public async Task<DepartmentDto?> GetByIdAsync(int id)
        {
            return await _context.Departments
                .Where(d => d.Id == id)
                .Select(d => new DepartmentDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    EmployeeCount = d.Employees.Count
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(DepartmentDto? Result, string? Error)> CreateAsync(CreateDepartmentDto dto)
        {
            if (await _context.Departments.AnyAsync(d => d.Name == dto.Name))
                return (null, $"A department named '{dto.Name}' already exists");

            var department = new Department { Name = dto.Name };
            _context.Departments.Add(department);
            await _context.SaveChangesAsync();

            return (new DepartmentDto { Id = department.Id, Name = department.Name, EmployeeCount = 0 }, null);
        }

        public async Task<(DepartmentDto? Result, string? Error)> UpdateAsync(int id, UpdateDepartmentDto dto)
        {
            var department = await _context.Departments
                .Include(d => d.Employees)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
                return (null, $"Department with id {id} does not exist");

            if (await _context.Departments.AnyAsync(d => d.Name == dto.Name && d.Id != id))
                return (null, $"A department named '{dto.Name}' already exists");

            department.Name = dto.Name;
            await _context.SaveChangesAsync();

            return (new DepartmentDto { Id = department.Id, Name = department.Name, EmployeeCount = department.Employees.Count }, null);
        }

        public async Task<(bool Success, string? Error)> DeleteAsync(int id)
        {
            var department = await _context.Departments
                .Include(d => d.Employees)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (department == null)
                return (false, $"Department with id {id} does not exist");

            if (department.Employees.Count > 0)
                return (false, "Cannot delete a department that still has employees");

            _context.Departments.Remove(department);
            await _context.SaveChangesAsync();
            return (true, null);
        }
    }
}
