using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HabitTracker.Model
{
    public class ReminderLog
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(Habit))]
        public int HabitId { get; set; }
        public Habit Habit { get; set; }

        public DateTime SentAt { get; set; }

        public ReminderStatus Status { get; set; }
    }

    public enum ReminderStatus
    { Sent, Failed }
}
