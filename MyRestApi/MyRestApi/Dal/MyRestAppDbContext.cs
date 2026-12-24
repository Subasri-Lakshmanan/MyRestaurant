using Microsoft.EntityFrameworkCore;
using MyRestApi.Models;

namespace MyRestApi.Dal;

public class MyRestAppDbContext(DbContextOptions<MyRestAppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(user => user.Email)
            .IsUnique();

        modelBuilder.Entity<Role>()
            .HasIndex(role => role.NormalizedRoleName)
            .IsUnique();

        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                RoleId = new Guid("f8ad5a51-0a6e-4d3e-9f4f-1e4f2dc5b101"),
                RoleName = "Admin",
                NormalizedRoleName = "ADMIN",
                ConcurrencyStamp = "seed-admin-v1"
            },
            new Role
            {
                RoleId = new Guid("f8ad5a51-0a6e-4d3e-9f4f-1e4f2dc5b102"),
                RoleName = "Customer",
                NormalizedRoleName = "CUSTOMER",
                ConcurrencyStamp = "seed-customer-v1"
            },
            new Role
            {
                RoleId = new Guid("f8ad5a51-0a6e-4d3e-9f4f-1e4f2dc5b103"),
                RoleName = "Employee",
                NormalizedRoleName = "EMPLOYEE",
                ConcurrencyStamp = "seed-employee-v1"
            });

        modelBuilder.Entity<UserRole>()
            .HasIndex(userRole => new { userRole.UserId, userRole.RoleId })
            .IsUnique();

        modelBuilder.Entity<UserRole>()
            .HasOne(userRole => userRole.User)
            .WithMany(user => user.UserRoles)
            .HasForeignKey(userRole => userRole.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserRole>()
            .HasOne(userRole => userRole.Role)
            .WithMany(role => role.UserRoles)
            .HasForeignKey(userRole => userRole.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserRole>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(userRole => userRole.AssignedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserSession>()
            .HasIndex(session => session.TokenHash)
            .IsUnique();

        modelBuilder.Entity<UserSession>()
            .HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
