using Microsoft.AspNetCore.Mvc;
using WebPush.Models;

namespace WebPush.Endpoints;

public static class ReminderEndpoints
{
    public static void MapReminderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/reminders");
        group.MapPost("", CreateReminder);
        group.MapGet("", GetUserReminders);
        group.MapPost("/{id:int}/snooze", SnoozeReminder);
        group.MapPost("/{id:int}/done", CompleteReminder);
    }

    public static async Task<IResult> CreateReminder(ReminderRequest request, HttpContext context, AppDbContext db)
    {
        var problems = new List<string>();
        if (string.IsNullOrEmpty(request.Text) || request.Text.Length > 200)
        {
            problems.Add("Text must be between 1 and 200 symbols");
        }

        if (request.InSeconds < 5 || request.InSeconds > 86400)
        {
            problems.Add("A reminder must go off in between 5 seconds and a day.");
        }

        if (problems.Count != 0)
        {
            return Results.BadRequest(problems);
        }
        var reminder = new Reminder
        {
            UserId = request.UserId,
            Text = request.Text,
            DueAt = DateTime.UtcNow.AddSeconds(request.InSeconds)
        };
        
        db.Reminders.Add(reminder);
        await db.SaveChangesAsync();

        var response = new ReminderResponse(reminder.Id, reminder.DueAt);

        return Results.Created($"/notifications/{reminder.Id}", response);
    }

    public static async Task<IResult> GetUserReminders([FromQuery] int userId, AppDbContext db)
    {
        var reminders = db.Reminders.Where(reminder => reminder.UserId == userId).ToList();
        return Results.Ok(reminders);
    }

    public static async Task<IResult> SnoozeReminder([FromRoute] int id, AppDbContext db)
    {
        var reminder = db.Reminders.FirstOrDefault(r => r.Id == id);
        if (reminder == null) return Results.NotFound();
        reminder.DueAt = DateTime.UtcNow.AddSeconds(15);
        reminder.SentAt = null;
        return Results.NoContent();
    }

    public static async Task<IResult> CompleteReminder([FromRoute] int id, AppDbContext db)
    {
        var reminder = db.Reminders.FirstOrDefault(r => r.Id == id);
        if (reminder == null) return Results.NotFound();
        reminder.DoneAt = DateTime.UtcNow;
        return Results.NoContent();
    }
}
