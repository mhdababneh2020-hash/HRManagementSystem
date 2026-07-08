using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HRManagementSystem.Dtos;
using HRManagementSystem.Models;
using HRManagementSystem.Services;

namespace HRManagementSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentsController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentsController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        // GET: api/departments — any authenticated user
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetDepartments()
        {
            return await _departmentService.GetAllAsync();
        }

        // GET: api/departments/5 — any authenticated user
        [Authorize]
        [HttpGet("{id}")]
        public async Task<ActionResult<DepartmentDto>> GetDepartment(int id)
        {
            var department = await _departmentService.GetByIdAsync(id);
            if (department == null) return NotFound();
            return department;
        }

        // POST: api/departments — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPost]
        public async Task<ActionResult<DepartmentDto>> CreateDepartment(CreateDepartmentDto dto)
        {
            var (created, error) = await _departmentService.CreateAsync(dto);
            if (error != null) return BadRequest(error);

            return CreatedAtAction(nameof(GetDepartment), new { id = created!.Id }, created);
        }

        // PUT: api/departments/5 — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id}")]
        public async Task<ActionResult<DepartmentDto>> UpdateDepartment(int id, UpdateDepartmentDto dto)
        {
            var (updated, error) = await _departmentService.UpdateAsync(id, dto);
            if (error != null)
                return error.Contains("does not exist") ? NotFound(error) : BadRequest(error);

            return updated!;
        }

        // DELETE: api/departments/5 — Admin only
        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var (deleted, error) = await _departmentService.DeleteAsync(id);
            if (!deleted)
                return error!.Contains("does not exist") ? NotFound(error) : BadRequest(error);

            return NoContent();
        }
    }
}
