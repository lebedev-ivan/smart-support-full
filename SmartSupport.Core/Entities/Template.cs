namespace SmartSupport.Core.Entities;
public class Template
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Subcategory { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string[] Keywords { get; set; } = Array.Empty<string>();
}