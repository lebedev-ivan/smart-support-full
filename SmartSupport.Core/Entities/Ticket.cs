namespace SmartSupport.Core.Entities;
public class Ticket
{
    public string Id { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "new";
    public Classification? Classification { get; set; }
    public List<Message> Messages { get; set; } = new();
}