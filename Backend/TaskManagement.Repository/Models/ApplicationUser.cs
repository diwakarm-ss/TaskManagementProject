
using Microsoft.AspNetCore.Identity;
using TaskManagement.Shared.Models;

namespace TaskManagement.Repository.Models
{
    public class ApplicationUser : IdentityUser
    {
        public int? TeamMemberId { get; set; }

        public TeamMember? TeamMember { get; set; }
    }
}
