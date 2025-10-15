namespace SmartSupport.Core.Entities;
public class Message
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Text { get; set; } = string.Empty;
    public string Type { get; set; } = "user"; // user, operator
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}