using TaskManagement.API.Services;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Repository.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Models;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.DTOs;
using TaskManagement.Business.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TaskManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,ProjectManager,Member")]
    public class ProjectsController : ControllerBase
    {
        private readonly IProjectService _projectService;

        private readonly ApplicationDbContext _db;
        private readonly IProjectMembershipRepository _memberships;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProjectsController(IProjectService projectService, ApplicationDbContext db,
            IProjectMembershipRepository memberships, UserManager<ApplicationUser> userManager)
        {
            _projectService = projectService;
            _db = db;
            _memberships = memberships;
            _userManager = userManager;
        }

        // GET: api/projects
        [HttpGet]
        public async Task<IActionResult> GetProjects(
    [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
    [FromQuery] string? search = null,
    [FromQuery] string sortBy = "id",
    [FromQuery] string sortDirection = "asc")
        {
            if (pageNumber < 1)
                return Problem(detail: "Page number must be greater than 0.", statusCode: StatusCodes.Status400BadRequest);

            if (pageSize < 1 || pageSize > 100)
                return Problem(detail: "Page size must be between 1 and 100.", statusCode: StatusCodes.Status400BadRequest);

            sortBy = sortBy.ToLowerInvariant();
            sortDirection = sortDirection.ToLowerInvariant();
            if (sortBy is not ("id" or "name" or "createdat") || sortDirection is not ("asc" or "desc"))
                return BadRequest("Invalid sort field or direction.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var isAdmin = User.IsInRole("Admin");

            var teamMemberId = User.UsesAssignmentScope() ? User.GetTeamMemberId() : null;
            if (User.UsesAssignmentScope() && teamMemberId == null)
                return Forbid();

            var result = await _projectService.GetProjectsAsync(
                pageNumber,
                pageSize,
                userId,
                isAdmin,
                teamMemberId, search, sortBy, sortDirection == "desc", HttpContext.RequestAborted);

            return Ok(result);
        }
        // GET: api/projects/1
        [HttpGet("{id}")]
        public async Task<ActionResult<ProjectResponseDto>> GetProjectById(int id)
        {
            if (!await CanReadProject(id))
                return Forbid();

            var project = await _projectService.GetProjectByIdAsync(id, HttpContext.RequestAborted);

            if (project == null)
                return NotFound();

            return Ok(project);
        }

        [HttpGet("{id:int}/members")]
        public async Task<IActionResult> GetMembers(int id)
        {
            if (!await CanReadProject(id))
                return Forbid();
            if (!await _db.Projects.AnyAsync(p => p.Id == id, HttpContext.RequestAborted))
                return NotFound();

            var members = await (from membership in _db.ProjectMemberships
                                 join user in _db.Users on membership.UserId equals user.Id
                                 where membership.ProjectId == id && user.TeamMember != null
                                 orderby user.TeamMember!.Name, user.Id
                                 select new { user.TeamMemberId, user.TeamMember!.Name, membership.Role })
                .ToListAsync(HttpContext.RequestAborted);
            return Ok(members);
        }

        [HttpPut("{id:int}/members/{teamMemberId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetMember(int id, int teamMemberId)
        {
            var cancellation = HttpContext.RequestAborted;
            if (!await _db.Projects.AnyAsync(p => p.Id == id, cancellation))
                return NotFound();

            var user = await _db.Users.SingleOrDefaultAsync(u => u.TeamMemberId == teamMemberId, cancellation);
            if (user == null)
                return NotFound("No account is linked to this team member.");

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.Contains("ProjectManager") ? "ProjectManager" : roles.Contains("Member") ? "Member" : null;
            if (role == null)
                return BadRequest("Only Member and ProjectManager accounts can join a project.");

            var membership = await _db.ProjectMemberships.SingleOrDefaultAsync(
                m => m.ProjectId == id && m.UserId == user.Id, cancellation);
            if (membership == null)
                _db.ProjectMemberships.Add(new ProjectMembership
                    { ProjectId = id, UserId = user.Id, Role = role });
            else
                membership.Role = role;

            await _db.SaveChangesAsync(cancellation);
            return NoContent();
        }

        [HttpDelete("{id:int}/members/{teamMemberId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RemoveMember(int id, int teamMemberId)
        {
            var users = _db.Users.Where(u => u.TeamMemberId == teamMemberId).Select(u => u.Id);
            var removed = await _db.ProjectMemberships
                .Where(m => m.ProjectId == id && users.Contains(m.UserId))
                .ExecuteDeleteAsync(HttpContext.RequestAborted);
            return removed == 0 ? NotFound() : NoContent();
        }

        private async Task<bool> CanReadProject(int id)
        {
            if (User.IsInRole("Admin"))
                return true;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (User.UsesAssignmentScope())
                return User.GetTeamMemberId() is int assigneeId && await _projectService.HasAssignedWorkItemsAsync(
                    id, assigneeId, HttpContext.RequestAborted);

            return userId != null && await _memberships.HasRoleAsync(id, userId, "ProjectManager", HttpContext.RequestAborted);
        }

        // POST: api/projects
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ProjectResponseDto>> CreateProject(
            CreateProjectDto dto)
        {
            var project = await _projectService.CreateProjectAsync(dto, HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetProjectById),
                new { id = project.Id },
                project);
        }

        // PUT: api/projects/1
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,ProjectManager")]
        public async Task<IActionResult> UpdateProject(
     int id, UpdateProjectDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var isAdmin = User.IsInRole("Admin");

            try
            {
                var updated = await _projectService.UpdateProjectAsync(
                    id, dto, userId, isAdmin, HttpContext.RequestAborted);

                if (!updated)
                    return NotFound();

                return NoContent();
            }
            catch (UnauthorizedAccessException )
            {
                return Forbid();
            }
        }

        // DELETE: api/projects/1
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            if (await _db.ProjectMemberships.AnyAsync(m => m.ProjectId == id, HttpContext.RequestAborted))
                return Conflict("Remove the project members before deleting this project.");

            var deleted = await _projectService.DeleteProjectAsync(id, HttpContext.RequestAborted);

            if (!deleted)
                return NotFound();

            return NoContent();
        }
    }
}
