using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HabitTracker.Model
{
    public class RoutineHabit
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(Routine))]
        public int RoutineId { get; set; }
        public Routine Routine { get; set; }

        [ForeignKey(nameof(Habit))]
        public int HabitId { get; set; }
        public Habit Habit { get; set; }
    }
}
