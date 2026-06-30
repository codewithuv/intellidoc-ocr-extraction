using IntelliDoc.Api.Services;

namespace IntelliDoc.Tests;

public class ExtractionEngineTests
{
    private const string SampleText =
        "ACME TECHNOLOGIES PVT LTD\n" +
        "Plot 14, Sector 62, Noida, Uttar Pradesh - 201309\n" +
        "GSTIN: 09ABCDE1234F1Z5    PAN: ABCDE1234F\n" +
        "Phone: +91 9876543210    Email: billing@acmetech.in\n\n" +
        "TAX INVOICE\n\n" +
        "Invoice Number: INV-2025-00871\n" +
        "Invoice Date: 14/05/2025\n" +
        "Due Date: 28/05/2025\n\n" +
        "Description                      Qty     Rate        Amount\n" +
        "Cloud Consulting Services         30     1000.00     30000.00\n" +
        "Azure Setup & Migration            1    10000.00     10000.00\n\n" +
        "                              Subtotal:              45000.00\n" +
        "                              CGST (9%):              4050.00\n" +
        "                              SGST (9%):              4050.00\n" +
        "                              Total:                 53100.00\n";

    private readonly RuleBasedExtractionEngine _engine = new();

    [Fact]
    public void Detects_document_type()
        => Assert.Equal("Tax Invoice", _engine.Extract(SampleText).DocumentType);

    [Fact]
    public void Extracts_invoice_number()
        => Assert.Equal("INV-2025-00871", _engine.Extract(SampleText).InvoiceNumber);

    [Fact]
    public void Normalises_dates_to_iso()
    {
        var fields = _engine.Extract(SampleText);
        Assert.Equal("2025-05-14", fields.InvoiceDate);
        Assert.Equal("2025-05-28", fields.DueDate);
    }

    [Fact]
    public void Extracts_amounts()
    {
        var fields = _engine.Extract(SampleText);
        Assert.Equal(45000.0, fields.Subtotal);
        Assert.Equal(53100.0, fields.Total);
        Assert.Equal(8100.0, fields.Tax); // CGST + SGST
    }

    [Fact]
    public void Extracts_indian_identifiers()
    {
        var fields = _engine.Extract(SampleText);
        Assert.Equal("09ABCDE1234F1Z5", fields.Gstin);
        Assert.Equal("ABCDE1234F", fields.Pan);
    }

    [Fact]
    public void Extracts_contacts()
    {
        var fields = _engine.Extract(SampleText);
        Assert.Contains("billing@acmetech.in", fields.Emails);
        Assert.Contains(fields.Phones, p => p.Contains("9876543210"));
    }

    [Fact]
    public void Extracts_line_items()
    {
        var items = _engine.Extract(SampleText).LineItems;
        Assert.Equal(2, items.Count);
        Assert.Equal("Cloud Consulting Services", items[0].Description);
        Assert.Equal(30, items[0].Qty);
        Assert.Equal(30000.0, items[0].Amount);
    }

    [Fact]
    public void Missing_fields_are_null_or_empty()
    {
        var fields = _engine.Extract("Just some random text with no invoice data.");
        Assert.Null(fields.InvoiceNumber);
        Assert.Null(fields.Total);
        Assert.Empty(fields.Emails);
    }
}
