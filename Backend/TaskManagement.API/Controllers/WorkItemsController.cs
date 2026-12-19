using TaskManagement.API.Services;
using TaskManagement.Business.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManagement.Repository.Data;
using TaskManagement.Shared.Models;

using Microsoft.AspNetCore.Mvc;
using TaskManagement.Shared.DTOs;
using TaskManagement.Business.Services.Interfaces;

namespace TaskManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,ProjectManager,Member")]
    public class WorkItemsController : ControllerBase
    {
        private readonly IWorkItemService _workItemService;
        private readonly IProjectService _projectService;

        private readonly ApplicationDbContext _db;
        private readonly IProjectMembershipRepository _memberships;

        public WorkItemsController(IWorkItemService workItemService, IProjectService projectService, ApplicationDbContext db,
            IProjectMembershipRepository memberships)
        {
            _workItemService = workItemService;
            _projectService = projectService;
            _db = db;
            _memberships = memberships;
        }

        // GET: api/workitems

        [HttpGet]
        [HttpGet("/api/projects/{routeProjectId:int}/workitems")]
        public async Task<IActionResult> GetWorkItems(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string? status = null,
    [FromQuery] string? priority = null,
    [FromQuery] int? assignedToId = null,
    [FromQuery] DateTime? dueDateFrom = null,
    [FromQuery] DateTime? dueDateTo = null,
        [FromQuery] string? search = null,
    [FromQuery] int? projectId = null,
    [FromQuery] string sortBy = "createdat",
    [FromQuery] string sortDirection = "desc",
    [FromRoute] int? routeProjectId = null)
        {
            if (pageNumber < 1)
                return Problem(detail: "Page number must be greater than 0.", statusCode: StatusCodes.Status400BadRequest);

            if (pageSize < 1 || pageSize > 100)
                return Problem(detail: "Page size must be between 1 and 100.", statusCode: StatusCodes.Status400BadRequest);

            if (assignedToId.HasValue && assignedToId.Value < 1)
                return Problem(detail: "AssignedToId must be greater than 0.", statusCode: StatusCodes.Status400BadRequest);

            // Date-only upper bounds include all times on the selected day.
            if (dueDateTo is DateTime end && end.TimeOfDay == TimeSpan.Zero && end.Date < DateTime.MaxValue.Date)
                dueDateTo = end.AddDays(1).AddTicks(-1);

            if (dueDateFrom.HasValue && dueDateTo.HasValue &&
                dueDateFrom.Value > dueDateTo.Value)
                return Problem(detail: "Due date from cannot be greater than due date to.", statusCode: StatusCodes.Status400BadRequest);

            projectId = routeProjectId ?? projectId;
            if (projectId is <= 0)
                return BadRequest("Project ID must be positive.");
            if (projectId.HasValue && !await CanAccessProject(projectId.Value))
                return Forbid();
            if (projectId.HasValue && !await ProjectExists(projectId.Value))
                return NotFound();

            sortBy = sortBy.Trim().ToLowerInvariant();
            sortDirection = sortDirection.Trim().ToLowerInvariant();
            if (sortBy is not ("createdat" or "title" or "status" or "priority" or "duedate") ||
                sortDirection is not ("asc" or "desc"))
                return BadRequest("Invalid sort field or direction.");
            if (!ValidFilter(status, WorkItemValues.Pending, WorkItemValues.InProgress, WorkItemValues.Completed) ||
                !ValidFilter(priority, WorkItemValues.Low, WorkItemValues.Medium, WorkItemValues.High))
                return BadRequest("Invalid status or priority.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Unauthorized();

            var isMember = User.UsesAssignmentScope();
            if (isMember)
            {
                if (User.GetTeamMemberId() is not int memberId ||
                    (assignedToId.HasValue && assignedToId != memberId))
                    return Forbid();

                assignedToId = memberId;
            }

            var result = await _workItemService.GetWorkItemsAsync(
                pageNumber,
                pageSize,
                status,
                priority,
                assignedToId,
                dueDateFrom,
                dueDateTo,
                search, projectId, User.IsInRole("ProjectManager") && !User.IsInRole("Admin") ? userId : null, "ProjectManager", sortBy, sortDirection == "desc", HttpContext.RequestAborted);

            return Ok(result);
        }
        // GET: api/workitems/1
        [HttpGet("{id}")]
        public async Task<ActionResult<WorkItemResponseDto>> GetWorkItemById(int id)
        {
            var item = await FindWorkItem(id);
            if (item == null)
                return NotFound();
            if (!await CanAccessWorkItem(item))
                return Forbid();

            var workItem = await _workItemService.GetWorkItemByIdAsync(id, HttpContext.RequestAborted);

            if (workItem == null)
                return NotFound();

            return Ok(workItem);
        }

        [HttpGet("{projectId:int}/summary")]
        [HttpGet("/api/projects/{projectId:int}/summary")]
        public async Task<IActionResult> GetProjectSummary(int projectId)
        {
            if (projectId <= 0)
                return Problem(detail: "ProjectId must be greater than 0.", statusCode: StatusCodes.Status400BadRequest);

            if (!await CanAccessProject(projectId))
                return Forbid();
            if (!await ProjectExists(projectId))
                return NotFound();

            var summary =  await _workItemService.GetProjectSummaryAsync(projectId, User.UsesAssignmentScope() ? User.GetTeamMemberId() : null, HttpContext.RequestAborted);

            if (summary == null)
                return Problem(detail: "Project not found.", statusCode: StatusCodes.Status404NotFound);

            return Ok(summary);
        }

        // POST: api/workitems
        [HttpPost]
        [Authorize(Roles = "Admin,ProjectManager")]
        public async Task<ActionResult<WorkItemResponseDto>> CreateWorkItem(
            CreateWorkItemDto dto)
        {
            if (!await CanAccessProject(dto.ProjectId))
                return Forbid();
            if (!await ProjectExists(dto.ProjectId))
                return NotFound();
            if (!await CanAssign(dto.ProjectId, dto.AssignedToId))
                return BadRequest("Choose an assignee from the project team.");

            var workItem = await _workItemService.CreateWorkItemAsync(dto, HttpContext.RequestAborted);

            return CreatedAtAction(
                nameof(GetWorkItemById),
                new { id = workItem.Id },
                workItem);
        }

        // PUT: api/workitems/1
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,ProjectManager")]
        public async Task<IActionResult> UpdateWorkItem(
            int id, UpdateWorkItemDto dto)
        {
            var item = await FindWorkItem(id);
            if (item == null)
                return NotFound();
            if (!await CanAccessProject(item.ProjectId) || !await CanAccessProject(dto.ProjectId))
                return Forbid();
            if (!await ProjectExists(dto.ProjectId))
                return NotFound();
            if ((item.ProjectId != dto.ProjectId || item.AssignedToId != dto.AssignedToId) &&
                !await CanAssign(dto.ProjectId, dto.AssignedToId))
                return BadRequest("Choose an assignee from the project team.");

            var updated =  await _workItemService.UpdateWorkItemAsync(id, dto, HttpContext.RequestAborted);

            if (!updated)
                return NotFound();

            return NoContent();
        }

        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, UpdateWorkItemStatusDto dto)
        {
            var item = await FindWorkItem(id);
            if (item == null)
                return NotFound();
            if (!await CanAccessWorkItem(item))
                return Forbid();

            return await _workItemService.UpdateStatusAsync(id, dto.Status, HttpContext.RequestAborted)
                ? NoContent() : NotFound();
        }

        private Task<bool> CanAccessWorkItem(WorkItem item) =>
            User.UsesAssignmentScope()
                ? Task.FromResult(User.GetTeamMemberId() is int memberId && item.AssignedToId == memberId)
                : CanAccessProject(item.ProjectId);

        private Task<WorkItem?> FindWorkItem(int id) =>
            _db.WorkItems.FirstOrDefaultAsync(w => w.Id == id, HttpContext.RequestAborted);

        private Task<bool> ProjectExists(int id) =>
            _db.Projects.AnyAsync(p => p.Id == id, HttpContext.RequestAborted);

        private async Task<bool> CanAccessProject(int projectId)
        {
            if (User.IsInRole("Admin"))
                return true;
            if (User.UsesAssignmentScope())
                return User.GetTeamMemberId() is int memberId && await _projectService.HasAssignedWorkItemsAsync(
                    projectId, memberId, HttpContext.RequestAborted);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return userId != null && await _memberships.HasRoleAsync(projectId, userId, "ProjectManager", HttpContext.RequestAborted);
        }

        private async Task<bool> CanAssign(int projectId, int? assigneeId)
        {
            if (!assigneeId.HasValue)
                return true;

            if (User.IsInRole("Admin"))
                return await _db.TeamMembers.AnyAsync(m => m.Id == assigneeId, HttpContext.RequestAborted);

            return await (from member in _db.ProjectMemberships
                          join user in _db.Users on member.UserId equals user.Id
                          where member.ProjectId == projectId && user.TeamMemberId == assigneeId
                          select member.Id).AnyAsync(HttpContext.RequestAborted);
        }

        private static bool ValidFilter(string? value, params string[] allowed) =>
            string.IsNullOrWhiteSpace(value) || allowed.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);

        // DELETE: api/workitems/1
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,ProjectManager")]
        public async Task<IActionResult> DeleteWorkItem(int id)
        {
            var item = await FindWorkItem(id);
            if (item == null)
                return NotFound();
            if (!await CanAccessWorkItem(item))
                return Forbid();

            var deleted =  await _workItemService.DeleteWorkItemAsync(id, HttpContext.RequestAborted);

            if (!deleted)
                return NotFound();

            return NoContent();
        }

        
    }
}
