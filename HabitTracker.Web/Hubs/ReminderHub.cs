using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace HabitTracker.Web.Hubs
{
    [Authorize]
    public class ReminderHub : Hub
    {
        public async Task SendReminder(string message)
        {
            await Clients.All.SendAsync("ReceiveReminder", message);
        }
    }
}