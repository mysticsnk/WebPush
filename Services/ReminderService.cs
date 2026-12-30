using Microsoft.EntityFrameworkCore;
using WebPush.Models;

namespace WebPush.Services;

public class ReminderService(IServiceScopeFactory scopeFactory, WebPushSender sender) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetService<AppDbContext>();

            var now = DateTime.UtcNow;
            
            var remindersToSend = await db.Reminders
                .Where(r => r.DueAt <= now && r.SentAt == null && r.DoneAt == null)
                .Take(100)
                .ToListAsync(stoppingToken);
            
            remindersToSend.ForEach(r => r.SentAt = DateTime.UtcNow);
            await db.SaveChangesAsync(stoppingToken);

            foreach (var reminder in remindersToSend)
            {
                await sender.SendAsync(reminder, stoppingToken);
            }
        }
    }
}
