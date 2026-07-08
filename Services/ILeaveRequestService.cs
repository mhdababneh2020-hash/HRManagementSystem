using HRManagementSystem.Dtos;

namespace HRManagementSystem.Services
{
    public interface ILeaveRequestService
    {
        Task<List<LeaveRequestDto>> GetAllAsync();
        Task<List<LeaveRequestDto>> GetByEmployeeAsync(int employeeId);
        Task<LeaveRequestDto?> GetByIdAsync(int id);
        Task<(LeaveRequestDto? Result, string? Error)> CreateAsync(int employeeId, CreateLeaveRequestDto dto);
        Task<(LeaveRequestDto? Result, string? Error)> ApproveAsync(int id);
        Task<(LeaveRequestDto? Result, string? Error)> RejectAsync(int id);
    }
}
