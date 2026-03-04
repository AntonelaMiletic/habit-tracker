using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HabitTracker.Model
{
    public class Habit
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(AppUser))]
        public string UserId { get; set; } = "";
        public AppUser? AppUser { get; set; }

        [Required]
        public string Name { get; set; } = "";

        public string? Description { get; set; }
        public string Category { get; set; }
        public string Icon { get; set; }
        public string Color { get; set; }
        public Priority Priority { get; set; } = Priority.Medium;
        public string? Frequency { get; set; }
        [NotMapped]
        public string[]? FrequencyArray { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public TimeSpan? ReminderTime { get; set; }
        public string? GoalPerDay { get; set; }
        public Status Status { get; set; } = Status.Active;

        public virtual ICollection<HabitEntry>? HabitEntries { get; set; }
        public virtual ICollection<RoutineHabit>? RoutineHabits { get; set; }
        public virtual ICollection<ReminderLog>? ReminderLogs { get; set; }
    }

    public enum Priority { Low, Medium, High }
    public enum Status { Active, Paused, Completed }
}
