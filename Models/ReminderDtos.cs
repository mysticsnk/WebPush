namespace WebPush.Models;

public record ReminderRequest(int UserId, string Text, int InSeconds);

public record ReminderResponse(int Id, DateTime DueAt);
