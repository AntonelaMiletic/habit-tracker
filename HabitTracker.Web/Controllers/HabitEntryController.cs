using HabitTracker.DAL;
using HabitTracker.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HabitTracker.Web.Controllers
{
    public class HabitEntryController : Controller
    {
        private readonly HabitDbContext _context;

        public HabitEntryController(HabitDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickAdd(HabitEntry entry)
        {
            entry.IsCompleted = Request.Form["IsCompleted"].ToString().Contains("true", StringComparison.OrdinalIgnoreCase);

            if (!ModelState.IsValid)
                return Json(new { success = false, errors = ModelState });

            var today = DateTime.Today;
            var existingEntry = await _context.HabitEntries
                .FirstOrDefaultAsync(e => e.HabitId == entry.HabitId && e.EntryDate.Date == today);

            if (existingEntry != null)
            {
                existingEntry.Note = entry.Note;
                existingEntry.ValueEntered = entry.ValueEntered;
                existingEntry.IsCompleted = entry.IsCompleted;
                existingEntry.EntryDate = DateTime.Now;
            }
            else
            {
                entry.EntryDate = DateTime.Now;
                _context.HabitEntries.Add(entry);
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                habitId = entry.HabitId,
                note = entry.Note,
                valueEntered = entry.ValueEntered,
                isCompleted = entry.IsCompleted
            });
        }


        [HttpPost]
        public async Task<IActionResult> Complete(int habitId)
        {
            var today = DateTime.Today;

            var entry = await _context.HabitEntries
                .FirstOrDefaultAsync(e => e.HabitId == habitId && e.EntryDate.Date == today);

            if (entry == null)
            {
                entry = new HabitEntry
                {
                    HabitId = habitId,
                    EntryDate = DateTime.Now,
                    IsCompleted = true
                };
                _context.HabitEntries.Add(entry);
            }
            else
            {
                entry.IsCompleted = true;
                entry.EntryDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Habit");
        }

        [HttpPost]
        public async Task<IActionResult> Uncomplete(int habitId)
        {
            var today = DateTime.Today;

            var entry = await _context.HabitEntries
                .FirstOrDefaultAsync(e => e.HabitId == habitId && e.EntryDate == today);

            if (entry != null)
            {
                entry.IsCompleted = false;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index", "Habit");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleComplete(int habitId, bool isCompleted)
        {
            var today = DateTime.Today;

            var entry = await _context.HabitEntries
                .FirstOrDefaultAsync(e => e.HabitId == habitId && e.EntryDate.Date == today);

            if (isCompleted)
            {
                if (entry == null)
                {
                    entry = new HabitEntry
                    {
                        HabitId = habitId,
                        EntryDate = DateTime.Now,
                        IsCompleted = true
                    };
                    _context.HabitEntries.Add(entry);
                }
                else
                {
                    entry.IsCompleted = true;
                    entry.EntryDate = DateTime.Now;
                }
            }
            else
            {
                if (entry != null)
                {
                    entry.IsCompleted = false;
                }
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> GetTodayEntry(int habitId)
        {
            var today = DateTime.Today;
            var entry = await _context.HabitEntries
                .FirstOrDefaultAsync(e => e.HabitId == habitId && e.EntryDate.Date == today);

            if (entry == null)
                return Json(null);

            return Json(new
            {
                note = entry.Note,
                valueEntered = entry.ValueEntered,
                isCompleted = entry.IsCompleted
            });
        }

        public async Task<IActionResult> History(int habitId, string returnUrl = null)
        {
            var habit = await _context.Habits
                .Include(h => h.HabitEntries)
                .FirstOrDefaultAsync(h => h.Id == habitId);

            if (habit == null)
                return NotFound();

            string referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                ViewBag.ReturnUrl = returnUrl;
            }
            else if (!string.IsNullOrEmpty(referer) && Url.IsLocalUrl(referer))
            {
                ViewBag.ReturnUrl = referer; 
            }
            else
            {
                ViewBag.ReturnUrl = null; 
            }

            var entries = habit.HabitEntries
                .OrderByDescending(e => e.EntryDate)
                .ToList();

            ViewBag.HabitName = habit.Name;
            return View(entries);
        }

    }
}
