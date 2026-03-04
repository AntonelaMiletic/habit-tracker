using Microsoft.AspNetCore.Mvc;
using HabitTracker.DAL;
using HabitTracker.Model;
using HabitTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HabitTracker.Web.Controllers
{
    [Authorize]
    public class StatisticsController : Controller
    {
        private readonly HabitDbContext _dbContext;
        private readonly UserManager<AppUser> _userManager;

        public StatisticsController(HabitDbContext dbContext, UserManager<AppUser> userManager)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string q = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var habitQuery = _dbContext.Habits
                .Where(h => h.UserId == user.Id)
                .Include(h => h.HabitEntries)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var needle = q.Trim().ToLower();
                habitQuery = habitQuery.Where(h => h.Name.ToLower().Contains(needle));
            }

            var habits = await habitQuery.ToListAsync();

            habits.ForEach(h => h.FrequencyArray = h.Frequency?.Split(',') ?? Array.Empty<string>());

            var results = habits.ToDictionary(
                h => h,
                h => StreakCalculator.Calculate(h)
            );

            ViewBag.Q = q; 
            return View(results); 
        }

        public async Task<IActionResult> Calendar(DateTime? startDate)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var start = startDate?.Date ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = start.AddMonths(1).AddDays(-1);

            var habits = await _dbContext.Habits
                .Where(h => h.UserId == user.Id)
                .Include(h => h.HabitEntries)
                .ToListAsync();

            var days = new List<object>();
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                var habitStatuses = habits.Select(habit =>
                {
                    var entry = habit.HabitEntries?.FirstOrDefault(e => e.EntryDate.Date == d.Date);
                    bool? isCompleted = entry != null ? entry.IsCompleted : (bool?)null;

                    var planDays = HabitTracker.Services.StreakCalculator.GetFrequencyDays(habit);
                    bool inRange = (!habit.StartDate.HasValue || d >= habit.StartDate.Value.Date)
                                && (!habit.EndDate.HasValue || d <= habit.EndDate.Value.Date);
                    bool isPlanned = inRange && planDays.Contains(d.DayOfWeek);

                    return new
                    {
                        HabitId = habit.Id,
                        HabitName = habit.Name,
                        IsCompleted = isCompleted,
                        IsPlanned = isPlanned      
                    };
                }).ToList();

                days.Add(new
                {
                    Date = d,
                    Habits = habitStatuses
                });
            }

            return View(days);
        }

        public async Task<IActionResult> Overview(string period = "month", int offset = 0)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var today = DateTime.Today;

            DateTime start, end;
            string label;

            switch ((period ?? "month").ToLowerInvariant())
            {
                case "week":
                    var baseMon = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
                    start = baseMon.AddDays(7 * offset).Date;
                    end = start.AddDays(6);
                    label = $"{start:dd MMM} – {end:dd MMM yyyy}";
                    break;

                case "year":
                    start = new DateTime(today.Year + offset, 1, 1);
                    end = start.AddYears(1).AddDays(-1);
                    label = $"{start:yyyy}";
                    break;

                case "all":
                    start = DateTime.MinValue.AddDays(1);
                    end = today;
                    label = "Cijelo vrijeme";
                    break;

                default:
                    var baseMonth = new DateTime(today.Year, today.Month, 1).AddMonths(offset);
                    start = baseMonth;
                    end = baseMonth.AddMonths(1).AddDays(-1);
                    label = $"{start:MMMM yyyy}";
                    period = "month";
                    break;
            }

            var windowEnd = end <= today ? end : today;

            var habits = await _dbContext.Habits
                .Where(h => h.UserId == user.Id)
                .Include(h => h.HabitEntries)
                .ToListAsync();

            int totalPlanned = 0, totalCompleted = 0, totalFailed = 0, totalSkipped = 0;

            var perHabit = new List<object>();
            var bestDaysCounts = new int[7]; 
            var topStreaks = new List<object>();

            foreach (var h in habits)
            {
                var loopStart = start.Date;
                if (h.StartDate.HasValue && h.StartDate.Value.Date > loopStart)
                    loopStart = h.StartDate.Value.Date;

                var loopEnd = windowEnd.Date;
                if (h.EndDate.HasValue && h.EndDate.Value.Date < loopEnd)
                    loopEnd = h.EndDate.Value.Date;

                if (loopEnd < loopStart) { continue; }

                var planDays = StreakCalculator.GetFrequencyDays(h);

                int planned = 0, completed = 0, failed = 0, skipped = 0;

                for (var d = loopStart; d <= loopEnd; d = d.AddDays(1))
                {
                    bool inRange = (!h.StartDate.HasValue || d >= h.StartDate.Value.Date)
                                   && (!h.EndDate.HasValue || d <= h.EndDate.Value.Date);
                    bool isPlanned = inRange && planDays.Contains(d.DayOfWeek);
                    if (!isPlanned) continue;

                    planned++;

                    var entry = (h.HabitEntries ?? new List<HabitEntry>())
                                .FirstOrDefault(e => e.EntryDate.Date == d.Date);

                    if (entry == null)
                    {
                        skipped++; 
                    }
                    else if (entry.IsCompleted)
                    {
                        completed++;
                        bestDaysCounts[(int)d.DayOfWeek]++;
                    }
                    else
                    {
                        failed++;
                    }
                }

                totalPlanned += planned;
                totalCompleted += completed;
                totalFailed += failed;
                totalSkipped += skipped;

                double percent = planned > 0 ? (100.0 * completed / planned) : 0;
                perHabit.Add(new
                {
                    HabitName = h.Name,
                    Percent = percent,
                    Planned = planned,
                    Completed = completed
                });

                var st = StreakCalculator.Calculate(h);
                topStreaks.Add(new { HabitName = h.Name, st.Current, st.Longest });
            }

            double success = totalPlanned > 0 ? (100.0 * totalCompleted / totalPlanned) : 0;

            var order = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };
            var bestDays = order
                .Select(d => new { Day = d.ToString(), Count = bestDaysCounts[(int)d] })
                .ToList();

            return View(new
            {
                Period = period.ToLowerInvariant(),
                Offset = offset,
                Label = label,
                Summary = new
                {
                    Success = success,
                    Completed = totalCompleted,
                    Failed = totalFailed,
                    Skipped = totalSkipped,   
                    Planned = totalPlanned   
                },
                PerHabit = perHabit.OrderByDescending(x => ((dynamic)x).Percent).ToList(),
                BestDays = bestDays,
                TopStreaks = topStreaks
                    .OrderByDescending(x => ((dynamic)x).Longest)
                    .ThenByDescending(x => ((dynamic)x).Current)
                    .Take(6)
                    .ToList()
            });
        }

        public async Task<IActionResult> Trends(int range = 14, int offset = 0, int? habitId = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            range = (range == 30 || range == 90) ? range : 14;

            var end = DateTime.Today.AddDays(range * offset);
            var start = end.AddDays(-(range - 1));

            var allHabits = await _dbContext.Habits
                .Where(h => h.UserId == user.Id)
                .Include(h => h.HabitEntries)
                .ToListAsync();

            var selected = (habitId.HasValue)
                ? allHabits.Where(h => h.Id == habitId.Value).ToList()
                : allHabits;

            var plannedByDate = new Dictionary<DateTime, int>();
            var plannedSets = new Dictionary<int, HashSet<DateTime>>(); 

            foreach (var h in selected)
            {
                var from = start.Date;
                if (h.StartDate.HasValue && h.StartDate.Value.Date > from)
                    from = h.StartDate.Value.Date;

                var to = end.Date;
                if (h.EndDate.HasValue && h.EndDate.Value.Date < to)
                    to = h.EndDate.Value.Date;

                if (to < from) continue;

                var set = new HashSet<DateTime>(StreakCalculator.PlannedDates(h, from, to));
                if (set.Count == 0) continue;

                plannedSets[h.Id] = set;
                foreach (var d in set)
                    plannedByDate[d] = plannedByDate.TryGetValue(d, out var c) ? c + 1 : 1;
            }

            var entries = await _dbContext.HabitEntries
                .Include(e => e.Habit)
                .Where(e => e.Habit.UserId == user.Id
                    && e.EntryDate.Date >= start && e.EntryDate.Date <= end
                    && (!habitId.HasValue || e.HabitId == habitId.Value))
                .ToListAsync();

            var plannedEntries = entries.Where(e =>
                plannedSets.TryGetValue(e.HabitId, out var set) && set.Contains(e.EntryDate.Date)
            ).ToList();

            var completedByDate = plannedEntries
                .Where(e => e.IsCompleted)
                .GroupBy(e => e.EntryDate.Date)
                .ToDictionary(g => g.Key, g => g.Count());

            int totalPlanned = 0, totalCompleted = 0, totalFailed = 0;
            foreach (var h in selected)
            {
                var ps = StreakCalculator.CalculatePeriod(h, start, end);
                totalPlanned += ps.Planned;
                totalCompleted += ps.Completed;
                totalFailed += ps.Failed;
            }
            var totalSkipped = Math.Max(0, totalPlanned - (totalCompleted + totalFailed));

            var dailyTrend = Enumerable.Range(0, range).Select(i =>
            {
                var d = start.AddDays(i).Date;
                plannedByDate.TryGetValue(d, out var planned);
                completedByDate.TryGetValue(d, out var comp);
                double rate = planned > 0 ? (100.0 * comp / planned) : 0;
                return new { DateLabel = d.ToString("dd MMM"), Completed = comp, Planned = planned, SuccessRate = rate };
            }).ToList();

            var weekday = new int[7];
            foreach (var e in plannedEntries.Where(e => e.IsCompleted))
                weekday[(int)e.EntryDate.DayOfWeek]++;

            var order = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };
            var byWeekday = order.Select(d => new { Day = d.ToString(), Count = weekday[(int)d] }).ToList();

            var label = $"{start:dd MMM} – {end:dd MMM yyyy}";

            return View(new
            {
                Range = range,
                Offset = offset,
                Label = label,
                HabitId = habitId,
                Habits = allHabits.Select(h => new { h.Id, h.Name }).OrderBy(h => h.Name).ToList(),
                DailyTrend = dailyTrend,
                Distribution = new { Completed = totalCompleted, Failed = totalFailed, Skipped = totalSkipped },
                ByWeekday = byWeekday
            });
        }
    }
}