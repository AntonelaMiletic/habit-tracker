using HabitTracker.DAL;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using HabitTracker.Web.Hubs;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using HabitTracker.Model;

namespace HabitTracker.Web.Services
{
    public class ReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(IServiceProvider serviceProvider, ILogger<ReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<HabitDbContext>();
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<ReminderHub>>();
                    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                    var now = DateTime.Now;
                    var habitsToRemind = await db.Habits
                        .Include(h => h.HabitEntries)
                        .Where(h => h.ReminderTime != null && 
                                    h.Status == Status.Active &&
                                    h.ReminderTime.Value.Hours == now.Hour &&
                                    h.ReminderTime.Value.Minutes == now.Minute &&
                                    !(h.HabitEntries.Any(e => e.EntryDate.Date == DateTime.Today && e.IsCompleted)))
                        .ToListAsync();

                    foreach (var habit in habitsToRemind)
                    {
                        var user = await userManager.FindByIdAsync(habit.UserId);
                        if (user == null) continue;

                        var userEmail = user.Email;
                        if (string.IsNullOrEmpty(userEmail)) continue;

                        string message = $"Reminder: Did you forget to complete your habit? {habit.Name} has not been completed today!";

                        await emailSender.SendEmailAsync(userEmail, "Habit reminder", message);

                        await hubContext.Clients.User(habit.UserId).SendAsync("ReceiveReminder", message);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Greška u ReminderService");
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}