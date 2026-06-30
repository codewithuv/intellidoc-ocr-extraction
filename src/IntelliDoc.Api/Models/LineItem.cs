namespace IntelliDoc.Api.Models;

/// <summary>A single line item parsed from a tabular section of a document.</summary>
public class LineItem
{
    public string Description { get; set; } = string.Empty;
    public int? Qty { get; set; }
    public double? Rate { get; set; }
    public double? Amount { get; set; }
}
