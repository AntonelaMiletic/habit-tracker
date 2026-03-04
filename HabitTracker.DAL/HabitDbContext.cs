using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using HabitTracker.Model;
using Microsoft.AspNetCore.Identity;

namespace HabitTracker.DAL
{
    public class HabitDbContext : IdentityDbContext<AppUser>
    {
        public HabitDbContext(DbContextOptions<HabitDbContext> options)
            : base(options)
        {
        }

        public DbSet<Habit> Habits { get; set; }
        public DbSet<HabitEntry> HabitEntries { get; set; }
        public DbSet<Routine> Routines { get; set; }
        public DbSet<RoutineHabit> RoutineHabits { get; set; }
        public DbSet<ReminderLog> ReminderLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<HabitEntry>()
                .HasIndex(e => new { e.HabitId, e.EntryDate })
                .IsUnique();
        }
    }
}
