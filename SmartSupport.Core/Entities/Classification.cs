namespace SmartSupport.Core.Entities;
public class Classification
{
    public string Category { get; set; } = string.Empty;
    public string Subcategory { get; set; } = string.Empty;
    public double Confidence { get; set; }
}