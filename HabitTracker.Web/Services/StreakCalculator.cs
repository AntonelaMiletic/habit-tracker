using HabitTracker.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HabitTracker.Services
{
    public record StreakResult(int Current, int Longest, double Average);

    public record PeriodStats(int Planned, int Completed, int Failed, double SuccessPercent);

    public static class StreakCalculator
    {
        public static StreakResult Calculate(Habit habit)
        {
            if (habit == null) return new StreakResult(0, 0, 0);
            var days = ParseDays(habit);
            if (days.Count == 0) return new StreakResult(0, 0, 0);

            var today = DateTime.Today;

            var start = (habit.StartDate?.Date)
                        ?? habit.HabitEntries?.OrderBy(e => e.EntryDate).FirstOrDefault()?.EntryDate.Date
                        ?? today; 

            var end = MinDate(today, habit.EndDate?.Date);

            var plannedDates = PlannedDatesBetween(start, end, days).ToList();

            var done = new HashSet<DateTime>(
                (habit.HabitEntries ?? Enumerable.Empty<HabitEntry>())
                .Where(e => e.IsCompleted)
                .Select(e => e.EntryDate.Date)
            );

            int longest = 0, run = 0;
            List<int> allStreaks = new(); 

            foreach (var d in plannedDates)
            {
                if (done.Contains(d)) run++;
                else
                {
                    if (run > 0) allStreaks.Add(run);
                    longest = Math.Max(longest, run);
                    run = 0;
                }
            }
            if (run > 0) allStreaks.Add(run);
            longest = Math.Max(longest, run);

            int current = 0;
            for (int i = plannedDates.Count - 1; i >= 0; i--)
            {
                var d = plannedDates[i];
                if (done.Contains(d)) current++;
                else break;
            }

            double average = allStreaks.Count > 0 ? allStreaks.Average() : 0;

            return new StreakResult(current, longest, average);
        }

        public static HashSet<DayOfWeek> GetFrequencyDays(Habit habit) => ParseDays(habit);

        public static IReadOnlyList<DateTime> PlannedDates(Habit habit, DateTime start, DateTime end)
            => PlannedDatesBetween(start, end, ParseDays(habit)).ToList();

        public static PeriodStats CalculatePeriod(Habit habit, DateTime start, DateTime end)
        {
            if (habit == null) return new PeriodStats(0, 0, 0, 0);

            var from = start.Date;
            if (habit.StartDate.HasValue && habit.StartDate.Value.Date > from)
                from = habit.StartDate.Value.Date;

            var to = end.Date;
            if (habit.EndDate.HasValue && habit.EndDate.Value.Date < to)
                to = habit.EndDate.Value.Date;

            if (to < from) return new PeriodStats(0, 0, 0, 0);

            var plannedDates = PlannedDates(habit, from, to);
            var plannedSet = new HashSet<DateTime>(plannedDates);

            var entriesOnPlanned = (habit.HabitEntries ?? new List<HabitEntry>())
                .Where(e => e.EntryDate.Date >= from && e.EntryDate.Date <= to
                         && plannedSet.Contains(e.EntryDate.Date))
                .ToList();

            int planned = plannedSet.Count;
            int completed = entriesOnPlanned.Count(e => e.IsCompleted);
            int failed = entriesOnPlanned.Count(e => !e.IsCompleted);
            double success = planned > 0 ? (100.0 * completed / planned) : 0;

            return new PeriodStats(planned, completed, failed, success);
        }

        private static HashSet<DayOfWeek> ParseDays(Habit habit)
        {
            var arr = habit.FrequencyArray ?? habit.Frequency?.Split(',') ?? Array.Empty<string>();
            return new HashSet<DayOfWeek>(
                arr.Where(s => !string.IsNullOrWhiteSpace(s))
                   .Select(s => (DayOfWeek)Enum.Parse(typeof(DayOfWeek), s.Trim(), ignoreCase: true))
            );
        }

        private static IEnumerable<DateTime> PlannedDatesBetween(DateTime start, DateTime end, HashSet<DayOfWeek> days)
        {
            if (end < start) yield break;
            for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
                if (days.Contains(d.DayOfWeek)) yield return d;
        }

        private static DateTime MinDate(DateTime a, DateTime? b) => b.HasValue && b.Value < a ? b.Value : a;
    }
}
