using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Data;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;

namespace HRManagementSystem.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly AppDbContext _context;

        public EmployeeService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<EmployeeDto>> GetAllAsync()
        {
            var employees = await _context.Employees
                .Include(e => e.Department)
                .ToListAsync();

            return employees.Select(ToDto).ToList();
        }

        public async Task<EmployeeDto?> GetByIdAsync(int id)
        {
            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == id);

            return employee == null ? null : ToDto(employee);
        }

        public async Task<(EmployeeDto? Result, string? Error)> CreateAsync(CreateEmployeeDto dto)
        {
            var department = await _context.Departments.FindAsync(dto.DepartmentId);
            if (department == null)
                return (null, $"Department with id {dto.DepartmentId} does not exist");

            if (await _context.Employees.AnyAsync(e => e.Email == dto.Email))
                return (null, $"An employee with email '{dto.Email}' already exists");

            var employee = new Employee
            {
                FullName = dto.FullName,
                Email = dto.Email,
                Position = dto.Position,
                DepartmentId = dto.DepartmentId,
                HireDate = dto.HireDate
            };

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            employee.Department = department;
            return (ToDto(employee), null);
        }

        public async Task<(EmployeeDto? Result, string? Error)> UpdateAsync(int id, UpdateEmployeeDto dto)
        {
            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
                return (null, $"Employee with id {id} does not exist");

            var department = await _context.Departments.FindAsync(dto.DepartmentId);
            if (department == null)
                return (null, $"Department with id {dto.DepartmentId} does not exist");

            if (await _context.Employees.AnyAsync(e => e.Email == dto.Email && e.Id != id))
                return (null, $"An employee with email '{dto.Email}' already exists");

            employee.FullName = dto.FullName;
            employee.Email = dto.Email;
            employee.Position = dto.Position;
            employee.DepartmentId = dto.DepartmentId;
            employee.HireDate = dto.HireDate;
            await _context.SaveChangesAsync();

            employee.Department = department;
            return (ToDto(employee), null);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return false;

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
            return true;
        }

        public const int InvitationValidDays = 7;

        public async Task<(InvitationDto? Result, string? Error)> InviteAsync(int employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null)
                return (null, $"Employee with id {employeeId} does not exist");

            // An invitation is pointless once the employee has an account —
            // registration would reject it anyway, so don't issue a dead token
            if (await _context.Users.AnyAsync(u => u.EmployeeId == employeeId))
                return (null, "This employee already has a user account");

            // Re-inviting overwrites any previous token, invalidating it
            var token = InvitationTokens.Generate();
            employee.InvitationTokenHash = InvitationTokens.Hash(token);
            employee.InvitationExpiresAtUtc = DateTime.UtcNow.AddDays(InvitationValidDays);
            await _context.SaveChangesAsync();

            return (new InvitationDto
            {
                EmployeeId = employee.Id,
                Token = token,
                ExpiresAtUtc = employee.InvitationExpiresAtUtc.Value
            }, null);
        }

        private static EmployeeDto ToDto(Employee e) => new()
        {
            Id = e.Id,
            FullName = e.FullName,
            Email = e.Email,
            Position = e.Position,
            HireDate = e.HireDate,
            DepartmentId = e.DepartmentId,
            DepartmentName = e.Department != null ? e.Department.Name : string.Empty
        };
    }
}
