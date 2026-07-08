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
    public class EmployeesController : ControllerBase
    {
        private readonly IEmployeeService _employeeService;

        public EmployeesController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        // GET: api/employees — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetEmployees()
        {
            return await _employeeService.GetAllAsync();
        }

        // GET: api/employees/me — the caller's own employee record
        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<EmployeeDto>> GetMyProfile()
        {
            var employeeId = GetCallerEmployeeId();
            if (employeeId == null)
                return BadRequest("Your account is not linked to an employee record");

            var employee = await _employeeService.GetByIdAsync(employeeId.Value);
            if (employee == null) return NotFound();
            return employee;
        }

        // GET: api/employees/5 — Admin, or the employee themself
        [Authorize]
        [HttpGet("{id}")]
        public async Task<ActionResult<EmployeeDto>> GetEmployee(int id)
        {
            if (!User.IsInRole(Roles.Admin) && GetCallerEmployeeId() != id)
                return Forbid();

            var employee = await _employeeService.GetByIdAsync(id);
            if (employee == null) return NotFound();
            return employee;
        }

        // POST: api/employees — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPost]
        public async Task<ActionResult<EmployeeDto>> CreateEmployee(CreateEmployeeDto dto)
        {
            var (created, error) = await _employeeService.CreateAsync(dto);
            if (error != null) return BadRequest(error);

            return CreatedAtAction(nameof(GetEmployee), new { id = created!.Id }, created);
        }

        // POST: api/employees/5/invite — Admin only; issues the one-time registration
        // token for this employee (the plaintext is only ever returned here)
        [Authorize(Roles = Roles.Admin)]
        [HttpPost("{id}/invite")]
        public async Task<ActionResult<InvitationDto>> InviteEmployee(int id)
        {
            var (invitation, error) = await _employeeService.InviteAsync(id);
            if (error != null)
                return error.Contains("does not exist") ? NotFound(error) : BadRequest(error);

            return invitation!;
        }

        // PUT: api/employees/5 — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id}")]
        public async Task<ActionResult<EmployeeDto>> UpdateEmployee(int id, UpdateEmployeeDto dto)
        {
            var (updated, error) = await _employeeService.UpdateAsync(id, dto);
            if (error != null)
                return error.Contains($"Employee with id {id}") ? NotFound(error) : BadRequest(error);

            return updated!;
        }

        // DELETE: api/employees/5 — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            var deleted = await _employeeService.DeleteAsync(id);
            if (!deleted) return NotFound();
            return NoContent();
        }

        private int? GetCallerEmployeeId()
        {
            var claim = User.FindFirstValue(AuthService.EmployeeIdClaim);
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}
