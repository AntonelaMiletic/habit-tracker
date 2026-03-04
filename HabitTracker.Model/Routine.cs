using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HabitTracker.Model
{
    public class Routine
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(AppUser))]
        public string UserId { get; set; } = "";
        public AppUser? User { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "Name is required")]
        public string Name { get; set; } = "";

        public string Description { get; set; }

        public virtual ICollection<RoutineHabit>? RoutineHabits { get; set; }
    }
}
