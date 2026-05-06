using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ITAssetManagement.Models;
using ITAssetManagement.Areas.Identity.Data;

namespace ITAssetManagement.Data
{
    public class ApplicationDbContext : IdentityDbContext<ITAssetManagementUser>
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

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Asset to Complaint relationship
          
            builder.Entity<Complaint>()
                .HasOne(c => c.Asset)
                .WithMany(a => a.Complaints)
                .HasForeignKey(c => c.AssetID)
                .HasPrincipalKey(a => a.Sl_No)
                .OnDelete(DeleteBehavior.Restrict);

            // Ignore unused legacy entities
            builder.Ignore<ITAssetManagement.Models.EmployeeRole>();
            builder.Ignore<ITAssetManagement.Models.MasterRole>();
        }
    }
}