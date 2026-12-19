
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using TaskManagement.Repository.Models;
using TaskManagement.Shared.Models;

namespace TaskManagement.Repository.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Project> Projects { get; set; } = null!;
        public DbSet<TeamMember> TeamMembers { get; set; } = null!;
        public DbSet<WorkItem> WorkItems { get; set; } = null!;
        public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
        public DbSet<ProjectMembership> ProjectMemberships { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                .HasOne(u => u.TeamMember)
                .WithOne()
                .HasForeignKey<ApplicationUser>(u => u.TeamMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProjectMembership>()
                .HasOne(pm => pm.Project)
                .WithMany()
                .HasForeignKey(pm => pm.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProjectMembership>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(pm => pm.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProjectMembership>()
                .HasIndex(pm => new { pm.ProjectId, pm.UserId })
                .IsUnique();

            builder.Entity<WorkItem>().Property(item => item.ProjectId).IsConcurrencyToken();
            builder.Entity<WorkItem>().Property(item => item.AssignedToId).IsConcurrencyToken();

            builder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TeamMember>()
                .HasIndex(t => t.Email)
                .IsUnique();
        }
    }
}
