using HRManagementSystem.Dtos;

namespace HRManagementSystem.Services
{
    public interface IDepartmentService
    {
        Task<List<DepartmentDto>> GetAllAsync();
        Task<DepartmentDto?> GetByIdAsync(int id);
        Task<(DepartmentDto? Result, string? Error)> CreateAsync(CreateDepartmentDto dto);
        Task<(DepartmentDto? Result, string? Error)> UpdateAsync(int id, UpdateDepartmentDto dto);
        Task<(bool Success, string? Error)> DeleteAsync(int id);
    }
}
