using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HabitTracker.Model
{
    public class HabitEntry
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(Habit))]
        public int HabitId { get; set; }
        public Habit? Habit { get; set; }

        [Required]
        public DateTime EntryDate { get; set; }

        public bool IsCompleted { get; set; } = false;
        public string? Note { get; set; }
        public int? ValueEntered { get; set; }
    }
}
