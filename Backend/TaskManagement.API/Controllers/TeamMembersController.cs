using Microsoft.EntityFrameworkCore;
using TaskManagement.Repository.Data;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Shared.DTOs;
using TaskManagement.Business.Services.Interfaces;

namespace TaskManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    public class TeamMembersController : ControllerBase
    {
        private readonly ITeamMemberService _teamMemberService;

        private readonly ApplicationDbContext _db;

        public TeamMembersController(ITeamMemberService teamMemberService, ApplicationDbContext db)
        {
            _teamMemberService = teamMemberService;
            _db = db;
        }

        // GET: api/teammembers
        
        [HttpGet]
        public async Task<IActionResult> GetTeamMembers(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string? search = null,
    [FromQuery] string sortBy = "id",
    [FromQuery] bool descending = false)
        {
            if (pageNumber < 1)
                return Problem(detail: "Page number must be greater than 0.", statusCode: StatusCodes.Status400BadRequest);

            if (pageSize < 1 || pageSize > 100)
                return Problem(detail: "Page size must be between 1 and 100.", statusCode: StatusCodes.Status400BadRequest);

            sortBy = sortBy.ToLowerInvariant();
            if (sortBy is not ("id" or "name"))
                return BadRequest("Invalid sort field.");

            var result = await _teamMemberService.GetTeamMembersAsync(pageNumber, pageSize, search, sortBy, descending, HttpContext.RequestAborted);

            return Ok(result);
        }

        // GET: api/teammembers/1
        [HttpGet("{id}")]
        public async Task<ActionResult<TeamMemberResponseDto>> GetTeamMemberById(int id)
        {
            var member = await _teamMemberService.GetTeamMemberByIdAsync(id, HttpContext.RequestAborted);

            if (member == null)
                return NotFound();

            return Ok(member);
        }

        // POST: api/teammembers
        [HttpPost]
        public async Task<ActionResult<TeamMemberResponseDto>> CreateTeamMember(CreateTeamMemberDto dto)
        {
            if (await _db.TeamMembers.AnyAsync(m => m.Email == dto.Email, HttpContext.RequestAborted))
                return Conflict("A team member already uses this email.");

            var member = await _teamMemberService.CreateTeamMemberAsync(dto, HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetTeamMemberById),
                new { id = member.Id },
                member);
        }

        // PUT: api/teammembers/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTeamMember(int id, UpdateTeamMemberDto dto)
        {
            if (await _db.TeamMembers.AnyAsync(m => m.Id != id && m.Email == dto.Email, HttpContext.RequestAborted))
                return Conflict("A team member already uses this email.");

            var updated = await _teamMemberService.UpdateTeamMemberAsync(id, dto, HttpContext.RequestAborted);

            if (!updated)
                return NotFound();

            return NoContent();
        }

        // DELETE: api/teammembers/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTeamMember(int id)
        {
            if (await _db.Users.AnyAsync(u => u.TeamMemberId == id, HttpContext.RequestAborted) ||
                await _db.WorkItems.AnyAsync(w => w.AssignedToId == id, HttpContext.RequestAborted))
                return Conflict("This team member has a linked account or assigned work items.");

            var deleted = await _teamMemberService.DeleteTeamMemberAsync(id, HttpContext.RequestAborted);

            if (!deleted)
                return NotFound();

            return NoContent();
        }
    }
}
