using System.Security.Claims;

namespace TaskManagement.API.Services;

internal static class MemberClaims
{
    public static bool UsesAssignmentScope(this ClaimsPrincipal user) =>
        user.IsInRole("Member") && !user.IsInRole("Admin") && !user.IsInRole("ProjectManager");

    public static int? GetTeamMemberId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue("teamMemberId"), out var id) && id > 0 ? id : null;
}