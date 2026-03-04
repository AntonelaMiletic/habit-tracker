using HabitTracker.Model;
using HabitTracker.DAL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HabitTracker.Services;

namespace HabitTracker.Web.Controllers
{
    [Authorize]
    public class HabitController : Controller
    {
        private readonly HabitDbContext _dbContext;
        private readonly UserManager<AppUser> _userManager;

        public HabitController(HabitDbContext dbContext, UserManager<AppUser> userManager)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string statusFilter = "active")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var habitsQuery = _dbContext.Habits
                .Where(h => h.UserId == user.Id)
                .Include(h => h.HabitEntries)
                .OrderBy(h => h.Name)
                .AsQueryable();

            if (statusFilter.ToLower() == "active")
            {
                habitsQuery = habitsQuery.Where(h => h.Status == Status.Active);
            }
            else if (statusFilter.ToLower() == "archived")
            {
                habitsQuery = habitsQuery.Where(h => h.Status == Status.Paused || h.Status == Status.Completed);
            }

            var habits = await habitsQuery.ToListAsync();

            habits.ForEach(h => h.FrequencyArray = h.Frequency?.Split(',') ?? new string[0]);

            var streaks = habits.ToDictionary(h => h.Id, h => StreakCalculator.Calculate(h));
            ViewBag.Streaks = streaks;

            ViewBag.StatusFilter = statusFilter;
            FillDropdownValues();

            return View(habits);
        }

        [Authorize]
        public async Task<IActionResult> Details(int? id = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            if (id == null) return NotFound();

            var habit = await _dbContext.Habits
                .Where(h => h.UserId == user.Id && h.Id == id)
                .FirstOrDefaultAsync();

            if (habit == null) return NotFound();

            habit.FrequencyArray = habit.Frequency?.Split(',') ?? new string[0];
            FillDropdownValues();
            return View(habit);
        }

        public IActionResult Create()
        {
            FillDropdownValues();
            return View(new Habit());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Habit model, string[]? FrequencyArray)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            model.UserId = user.Id;

            if (FrequencyArray == null || !FrequencyArray.Any())
            {
                ModelState.AddModelError("FrequencyArray", "Frequency is required.");
            }
            else
            {
                model.Frequency = string.Join(",", FrequencyArray);
            }

            if (ModelState.IsValid)
            {
                _dbContext.Habits.Add(model);
                await _dbContext.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            FillDropdownValues();
            return View(model);
        }

        [Authorize]
        [ActionName(nameof(Edit))]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var habit = await _dbContext.Habits
                .Where(h => h.UserId == user.Id && h.Id == id)
                .FirstOrDefaultAsync();

            if (habit == null) return NotFound();

            habit.FrequencyArray = habit.Frequency?.Split(',') ?? new string[0];
            FillDropdownValues();
            return View(habit);
        }

        [Authorize]
        [HttpPost]
        [ActionName(nameof(Edit))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int id, string[]? FrequencyArray)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var habit = await _dbContext.Habits
                .Where(h => h.UserId == user.Id && h.Id == id)
                .FirstOrDefaultAsync();

            if (habit == null) return NotFound();

            var ok = await TryUpdateModelAsync(habit, "",
                h => h.Name,
                h => h.Description,
                h => h.Category,
                h => h.Icon,
                h => h.Color,
                h => h.Priority,
                h => h.StartDate,
                h => h.EndDate,
                h => h.ReminderTime,
                h => h.GoalPerDay,
                h => h.Status
            );

            if (FrequencyArray == null || !FrequencyArray.Any())
            {
                ModelState.AddModelError("FrequencyArray", "Frequency is required.");
            }
            else
            {
                habit.Frequency = string.Join(",", FrequencyArray);
            }

            if (!ModelState.IsValid)
            {
                FillDropdownValues();
                return View();
            }

            if (ok && ModelState.IsValid)
            {
                if (habit.Status != Status.Active)
                {
                    if (!habit.EndDate.HasValue || habit.EndDate.Value.Date > DateTime.Today)
                        habit.EndDate = DateTime.Today;
                }
                else
                {
                    if (habit.EndDate.HasValue) habit.EndDate = null;
                }

                await _dbContext.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            FillDropdownValues();
            return View(habit);
        }

        [Authorize]
        public async Task<IActionResult> Delete(int? id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            if (id == null) return NotFound();

            var habit = await _dbContext.Habits
                .Where(h => h.UserId == user.Id && h.Id == id)
                .FirstOrDefaultAsync();

            if (habit == null) return NotFound();

            habit.FrequencyArray = habit.Frequency?.Split(',') ?? new string[0];
            FillDropdownValues();
            return View(habit);
        }

        [Authorize]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var habit = await _dbContext.Habits
                .Where(h => h.UserId == user.Id && h.Id == id)
                .FirstOrDefaultAsync();

            if (habit == null) return NotFound();

            _dbContext.Habits.Remove(habit);
            await _dbContext.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize]
        public async Task<IActionResult> DailyHabits(DateTime? date, string category = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var selectedDate = date ?? DateTime.Today;
            var dayName = selectedDate.DayOfWeek.ToString();

            var habits = await _dbContext.Habits
                .Include(h => h.HabitEntries)
                .Where(h => h.UserId == user.Id && h.Status == Status.Active)
                .ToListAsync();

            habits.ForEach(h => h.FrequencyArray = h.Frequency?.Split(',') ?? new string[0]);

            var dailyHabits = habits.Where(h => h.FrequencyArray.Contains(dayName)).ToList();

            if (!string.IsNullOrEmpty(category))
                dailyHabits = dailyHabits.Where(h => h.Category == category).ToList();

            int total = dailyHabits.Count;
            int completed = dailyHabits.Count(h =>
                h.HabitEntries.Any(e => e.EntryDate.Date == selectedDate.Date && e.IsCompleted));

            double progress = total > 0 ? (double)completed / total * 100 : 0;

            ViewBag.SelectedDate = selectedDate;
            ViewBag.Progress = progress;
            ViewBag.Categories = habits.Select(h => h.Category).Distinct().ToList();
            ViewBag.SelectedCategory = category;

            return View(dailyHabits);
        }

        private void FillDropdownValues()
        {
            var categoryData = new Dictionary<string, (string Icon, string Color)>
            {
                { "Fitness", ("fa-dumbbell", "#FF5733") },
                { "Work", ("fa-briefcase", "#007BFF") },
                { "Cleaning", ("fa-broom", "#FFC300") },
                { "Mental health", ("fa-brain", "#8E44AD") },
                { "Art", ("fa-paint-brush", "#E67E22") },
                { "Hobbies", ("fa-guitar", "#2ECC71") },
                { "Finance", ("fa-coins", "#27AE60") },
                { "Organizing", ("fa-calendar-alt", "#3498DB") },
                { "Social", ("fa-handshake", "#E74C3C") },
                { "Self-care", ("fa-bath", "#F39C12") },
                { "Education", ("fa-book", "#2980B9") },
                { "Health", ("fa-apple-alt", "#C0392B") },
                { "Productivity", ("fa-hourglass-half", "#16A085") }
            };

            ViewBag.CategoryItems = categoryData.Select(c => new SelectListItem(c.Key, c.Key)).ToList();
            ViewBag.CategoryMeta = categoryData;

            ViewBag.FrequencyDays = new List<SelectListItem>
            {
                new SelectListItem("Monday", "Monday"),
                new SelectListItem("Tuesday", "Tuesday"),
                new SelectListItem("Wednesday", "Wednesday"),
                new SelectListItem("Thursday", "Thursday"),
                new SelectListItem("Friday", "Friday"),
                new SelectListItem("Saturday", "Saturday"),
                new SelectListItem("Sunday", "Sunday")
            };

            ViewBag.PriorityItems = System.Enum.GetValues(typeof(Priority))
                .Cast<Priority>()
                .Select(p => new SelectListItem(p.ToString(), p.ToString()))
                .ToList();

            ViewBag.StatusItems = System.Enum.GetValues(typeof(Status))
                .Cast<Status>()
                .Select(s => new SelectListItem(s.ToString(), s.ToString()))
                .ToList();
        }
    }
}