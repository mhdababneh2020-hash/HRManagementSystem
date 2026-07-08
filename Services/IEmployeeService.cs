using HRManagementSystem.Dtos;

namespace HRManagementSystem.Services
{
    public interface IEmployeeService
    {
        Task<List<EmployeeDto>> GetAllAsync();
        Task<EmployeeDto?> GetByIdAsync(int id);
        Task<(EmployeeDto? Result, string? Error)> CreateAsync(CreateEmployeeDto dto);
        Task<(EmployeeDto? Result, string? Error)> UpdateAsync(int id, UpdateEmployeeDto dto);
        Task<bool> DeleteAsync(int id);
        Task<(InvitationDto? Result, string? Error)> InviteAsync(int employeeId);
    }
}
