using ef_walk_tree.Models;
using Microsoft.EntityFrameworkCore;

namespace ef_walk_tree.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Models.Task> Tasks => Set<Models.Task>();
    public DbSet<PhoneAgent> PhoneAgents => Set<PhoneAgent>();
    public DbSet<Form> Forms => Set<Form>();
    public DbSet<Calendar> Calendars => Set<Calendar>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TeamMember relationships
        modelBuilder
            .Entity<TeamMember>()
            .HasOne(tm => tm.User)
            .WithMany(u => u.TeamMembers)
            .HasForeignKey(tm => tm.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<TeamMember>()
            .HasOne(tm => tm.Team)
            .WithMany(t => t.TeamMembers)
            .HasForeignKey(tm => tm.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Each user can only belong to one team
        modelBuilder.Entity<TeamMember>().HasIndex(tm => tm.UserId).IsUnique();

        // Workspace relationships
        modelBuilder
            .Entity<Workspace>()
            .HasOne(w => w.Team)
            .WithMany(t => t.Workspaces)
            .HasForeignKey(w => w.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Workspace>()
            .HasOne(w => w.CreatedByUser)
            .WithMany(u => u.CreatedWorkspaces)
            .HasForeignKey(w => w.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Project relationships
        modelBuilder
            .Entity<Project>()
            .HasOne(p => p.Workspace)
            .WithMany(w => w.Projects)
            .HasForeignKey(p => p.WorkspaceId);

        modelBuilder
            .Entity<Project>()
            .HasOne(p => p.Team)
            .WithMany(t => t.Projects)
            .HasForeignKey(p => p.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Project>()
            .HasOne(p => p.CreatedByUser)
            .WithMany(u => u.CreatedProjects)
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Task relationships
        modelBuilder
            .Entity<Models.Task>()
            .HasOne(t => t.Project)
            .WithMany(p => p.Tasks)
            .HasForeignKey(t => t.ProjectId);

        modelBuilder
            .Entity<Models.Task>()
            .HasOne(t => t.Team)
            .WithMany()
            .HasForeignKey(t => t.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Models.Task>()
            .HasOne(t => t.CreatedByUser)
            .WithMany(u => u.CreatedTasks)
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // PhoneAgent relationships
        modelBuilder
            .Entity<PhoneAgent>()
            .HasOne(pa => pa.Team)
            .WithMany(t => t.PhoneAgents)
            .HasForeignKey(pa => pa.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Form relationships (one-to-one with PhoneAgent)
        modelBuilder
            .Entity<Form>()
            .HasOne(f => f.PhoneAgent)
            .WithOne(pa => pa.Form)
            .HasForeignKey<Form>(f => f.PhoneAgentId);

        modelBuilder
            .Entity<Form>()
            .HasOne(f => f.Team)
            .WithMany(t => t.Forms)
            .HasForeignKey(f => f.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Calendar relationships
        modelBuilder
            .Entity<Calendar>()
            .HasOne(c => c.User)
            .WithMany(u => u.Calendars)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Calendar>()
            .HasOne(c => c.Team)
            .WithMany(t => t.Calendars)
            .HasForeignKey(c => c.TeamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
