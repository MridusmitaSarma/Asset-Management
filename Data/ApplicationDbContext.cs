using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ITAssetManagement.Models;

namespace ITAssetManagement.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Asset> Assets { get; set; }
        public DbSet<Complaint> Complaints { get; set; }
        public DbSet<EmployeeRole> EmployeeRoles { get; set; }
        public DbSet<MasterRole> MasterRoles { get; set; }
        public DbSet<Notification> Notifications { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EmployeeRole>()
                .HasKey(e => new { e.EmpID, e.RoleID });
        }
    }
}

