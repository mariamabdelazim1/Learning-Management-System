using eLearning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Infrastructure.Persistence
{
    public class eLearningDbContext : DbContext
    {
        public eLearningDbContext(DbContextOptions<eLearningDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<EnrollmentPivot> EnrollmentPivots { get; set; }
        public DbSet<Leaderboard> Leaderboards { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Week> Weeks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User Inheritance 
            modelBuilder.Entity<User>()
                .HasDiscriminator<string>("Discriminator")
                .HasValue<User>("User")
                .HasValue<Student>("Student")
                .HasValue<Teacher>("Teacher")
                .HasValue<Admin>("Admin");

            // One-to-many relationship between Leaderboard and Student (User)
            modelBuilder.Entity<Leaderboard>()
                .HasMany(l => l.Students)  // One leaderboard can have many students
                .WithOne(s => s.Leaderboard)  // Each student has one leaderboard
                .HasForeignKey(s => s.LeaderboardId)  // LeaderboardId in Student table acts as the foreign key
                .OnDelete(DeleteBehavior.Cascade);  // Cascading delete if Leaderboard is deleted

        }
    }
}
