using Microsoft.EntityFrameworkCore;
using HRManagementSystem.Data;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;

namespace HRManagementSystem.Services
{
    public class LeaveRequestService : ILeaveRequestService
    {
        private readonly AppDbContext _context;

        public LeaveRequestService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<LeaveRequestDto>> GetAllAsync()
        {
            var requests = await _context.LeaveRequests
                .Include(l => l.Employee)
                .ToListAsync();

            return requests.Select(ToDto).ToList();
        }

        public async Task<List<LeaveRequestDto>> GetByEmployeeAsync(int employeeId)
        {
            var requests = await _context.LeaveRequests
                .Where(l => l.EmployeeId == employeeId)
                .Include(l => l.Employee)
                .ToListAsync();

            return requests.Select(ToDto).ToList();
        }

        public async Task<LeaveRequestDto?> GetByIdAsync(int id)
        {
            var request = await _context.LeaveRequests
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);

            return request == null ? null : ToDto(request);
        }

        public async Task<(LeaveRequestDto? Result, string? Error)> CreateAsync(int employeeId, CreateLeaveRequestDto dto)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null)
                return (null, $"Employee with id {employeeId} does not exist");

            if (dto.EndDate < dto.StartDate)
                return (null, "EndDate must be on or after StartDate");

            // A rejected request does not block the period; pending/approved ones do
            var overlaps = await _context.LeaveRequests.AnyAsync(l =>
                l.EmployeeId == employeeId &&
                l.Status != LeaveStatus.Rejected &&
                l.StartDate <= dto.EndDate &&
                l.EndDate >= dto.StartDate);

            if (overlaps)
                return (null, "You already have a pending or approved leave request overlapping this period");

            var request = new LeaveRequest
            {
                EmployeeId = employeeId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Reason = dto.Reason,
                Status = LeaveStatus.Pending
            };

            _context.LeaveRequests.Add(request);
            await _context.SaveChangesAsync();

            request.Employee = employee;
            return (ToDto(request), null);
        }

        public Task<(LeaveRequestDto? Result, string? Error)> ApproveAsync(int id)
            => DecideAsync(id, LeaveStatus.Approved);

        public Task<(LeaveRequestDto? Result, string? Error)> RejectAsync(int id)
            => DecideAsync(id, LeaveStatus.Rejected);

        private async Task<(LeaveRequestDto? Result, string? Error)> DecideAsync(int id, LeaveStatus decision)
        {
            var request = await _context.LeaveRequests
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (request == null)
                return (null, $"Leave request with id {id} does not exist");

            // Decisions are final: only a pending request can be approved or rejected
            if (request.Status != LeaveStatus.Pending)
                return (null, $"Only pending requests can be {decision.ToString().ToLower()}; this one is already {request.Status}");

            request.Status = decision;
            await _context.SaveChangesAsync();

            return (ToDto(request), null);
        }

        private static LeaveRequestDto ToDto(LeaveRequest l) => new()
        {
            Id = l.Id,
            EmployeeId = l.EmployeeId,
            EmployeeName = l.Employee != null ? l.Employee.FullName : string.Empty,
            StartDate = l.StartDate,
            EndDate = l.EndDate,
            Reason = l.Reason,
            Status = l.Status
        };
    }
}
