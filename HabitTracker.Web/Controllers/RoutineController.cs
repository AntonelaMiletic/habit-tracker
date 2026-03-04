using Microsoft.AspNetCore.Mvc;
using HabitTracker.DAL;
using HabitTracker.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HabitTracker.Web.Controllers
{
    [Authorize]
    public class RoutineController : Controller
    {
        private readonly HabitDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public RoutineController(HabitDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();
            var routines = await _context.Routines
                .Where(r => r.UserId == userId)
                .Include(r => r.RoutineHabits)
                .ThenInclude(rh => rh.Habit)
                .ToListAsync();

            return View(routines);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Routine routine)
        {
            Console.WriteLine("POST Create reached");
            Console.WriteLine($"Name: {routine.Name}, Description: {routine.Description}");
            if (ModelState.IsValid)
            {
                var userId = _userManager.GetUserId(User);
                routine.UserId = userId;
                _context.Routines.Add(routine);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                Console.WriteLine($"ModelState error: {error.ErrorMessage}");
            }

            return View(routine);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var routine = await _context.Routines.FindAsync(id);
            if (routine == null || routine.UserId != GetUserId())
                return NotFound();

            return View(routine);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Routine routine)
        {
            if (id != routine.Id)
                return NotFound();

            var existingRoutine = await _context.Routines.FindAsync(id);
            if (existingRoutine == null || existingRoutine.UserId != GetUserId())
                return NotFound();

            if (ModelState.IsValid)
            {
                existingRoutine.Name = routine.Name;
                existingRoutine.Description = routine.Description;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(routine);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = GetUserId();

            var routine = await _context.Routines
                .Include(r => r.RoutineHabits)
                .ThenInclude(rh => rh.Habit)
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (routine == null)
                return NotFound();

            var userHabits = await _context.Habits
                .Where(h => h.UserId == userId && h.Status == Status.Active)
                .OrderBy(h => h.Name)
                .ToListAsync();

            ViewBag.UserHabits = userHabits;
            return View(routine);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddHabit(int routineId, int habitId)
        {
            var userId = GetUserId();

            var routine = await _context.Routines
                .FirstOrDefaultAsync(r => r.Id == routineId && r.UserId == userId);
            if (routine == null)
                return NotFound();

            var habit = await _context.Habits
                .FirstOrDefaultAsync(h => h.Id == habitId && h.UserId == userId && h.Status == Status.Active);
            if (habit == null)
            {
                TempData["Error"] = "You can only add active habits.";
                return RedirectToAction(nameof(Details), new { id = routineId });
            }

            if (!await _context.RoutineHabits.AnyAsync(rh => rh.RoutineId == routineId && rh.HabitId == habitId))
            {
                _context.RoutineHabits.Add(new RoutineHabit { RoutineId = routineId, HabitId = habitId });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = routineId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveHabit(int routineId, int habitId)
        {
            var rh = await _context.RoutineHabits
                .FirstOrDefaultAsync(x => x.RoutineId == routineId && x.HabitId == habitId);

            if (rh != null)
            {
                _context.RoutineHabits.Remove(rh);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = routineId });
        }

        public async Task<IActionResult> Delete(int id)
        {
            var routine = await _context.Routines
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == GetUserId());
            if (routine == null)
                return NotFound();

            return View(routine);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var routine = await _context.Routines
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == GetUserId());

            if (routine != null)
            {
                _context.Routines.Remove(routine);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
