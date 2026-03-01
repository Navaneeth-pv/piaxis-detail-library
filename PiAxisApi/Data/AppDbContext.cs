using Microsoft.EntityFrameworkCore;
using PiAxisApi.Models;

namespace PiAxisApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Detail> Details { get; set; }
        public DbSet<DetailUsageRule> DetailUsageRules { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Detail>().ToTable("details");
            modelBuilder.Entity<DetailUsageRule>().ToTable("detail_usage_rules");
            modelBuilder.Entity<User>().ToTable("users");

            modelBuilder.Entity<DetailUsageRule>()
                .HasOne(r => r.Detail)
                .WithMany(d => d.UsageRules)
                .HasForeignKey(r => r.DetailId);
        }
    }
}