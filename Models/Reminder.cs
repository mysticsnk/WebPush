namespace WebPush.Models;

public class Reminder
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DoneAt { get; set; }
    
}
