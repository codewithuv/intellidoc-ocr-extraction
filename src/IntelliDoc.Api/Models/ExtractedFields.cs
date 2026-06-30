namespace IntelliDoc.Api.Models;

/// <summary>Structured fields extracted from a document's text.</summary>
public class ExtractedFields
{
    public string? DocumentType { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? InvoiceDate { get; set; }
    public string? DueDate { get; set; }
    public string? Vendor { get; set; }
    public string? Currency { get; set; }
    public double? Subtotal { get; set; }
    public double? Tax { get; set; }
    public double? Total { get; set; }
    public List<string> Emails { get; set; } = new();
    public List<string> Phones { get; set; } = new();
    public string? Gstin { get; set; }
    public string? Pan { get; set; }
    public List<LineItem> LineItems { get; set; } = new();
}
