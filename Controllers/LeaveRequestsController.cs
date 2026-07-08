using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LeaveRequestsController : ControllerBase
    {
        private readonly ILeaveRequestService _leaveRequestService;

        public LeaveRequestsController(ILeaveRequestService leaveRequestService)
        {
            _leaveRequestService = leaveRequestService;
        }

        // GET: api/leaverequests — Admin sees everything
        [Authorize(Roles = Roles.Admin)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<LeaveRequestDto>>> GetLeaveRequests()
        {
            return await _leaveRequestService.GetAllAsync();
        }

        // GET: api/leaverequests/my — the caller's own requests
        [Authorize]
        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<LeaveRequestDto>>> GetMyLeaveRequests()
        {
            var employeeId = GetCallerEmployeeId();
            if (employeeId == null)
                return BadRequest("Your account is not linked to an employee record");

            return await _leaveRequestService.GetByEmployeeAsync(employeeId.Value);
        }

        // GET: api/leaverequests/5 — Admin, or the request's owner
        [Authorize]
        [HttpGet("{id}")]
        public async Task<ActionResult<LeaveRequestDto>> GetLeaveRequest(int id)
        {
            var request = await _leaveRequestService.GetByIdAsync(id);
            if (request == null) return NotFound();

            if (!User.IsInRole(Roles.Admin) && GetCallerEmployeeId() != request.EmployeeId)
                return Forbid();

            return request;
        }

        // POST: api/leaverequests — employees create requests for themselves;
        // the employee id always comes from the JWT, never from the request body
        [Authorize]
        [HttpPost]
        public async Task<ActionResult<LeaveRequestDto>> CreateLeaveRequest(CreateLeaveRequestDto dto)
        {
            var employeeId = GetCallerEmployeeId();
            if (employeeId == null)
                return BadRequest("Your account is not linked to an employee record");

            var (created, error) = await _leaveRequestService.CreateAsync(employeeId.Value, dto);
            if (error != null) return BadRequest(error);

            return CreatedAtAction(nameof(GetLeaveRequest), new { id = created!.Id }, created);
        }

        // PUT: api/leaverequests/5/approve — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id}/approve")]
        public async Task<ActionResult<LeaveRequestDto>> ApproveLeaveRequest(int id)
        {
            var (result, error) = await _leaveRequestService.ApproveAsync(id);
            if (error != null)
                return error.Contains("does not exist") ? NotFound(error) : BadRequest(error);

            return result!;
        }

        // PUT: api/leaverequests/5/reject — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id}/reject")]
        public async Task<ActionResult<LeaveRequestDto>> RejectLeaveRequest(int id)
        {
            var (result, error) = await _leaveRequestService.RejectAsync(id);
            if (error != null)
                return error.Contains("does not exist") ? NotFound(error) : BadRequest(error);

            return result!;
        }

        private int? GetCallerEmployeeId()
        {
            var claim = User.FindFirstValue(AuthService.EmployeeIdClaim);
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}
