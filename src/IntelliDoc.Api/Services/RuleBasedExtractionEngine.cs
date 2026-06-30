using System.Globalization;
using System.Text.RegularExpressions;
using IntelliDoc.Api.Models;

namespace IntelliDoc.Api.Services;

/// <summary>
/// Deterministic, explainable rule-based extraction engine. All regular
/// expressions live here so the rules are easy to audit and extend.
/// </summary>
public partial class RuleBasedExtractionEngine : IExtractionEngine
{
    public ExtractedFields Extract(string text)
    {
        return new ExtractedFields
        {
            DocumentType = DetectDocumentType(text),
            InvoiceNumber = FirstGroup(InvoiceNumberRegex(), text),
            InvoiceDate = NormaliseDate(FirstGroup(InvoiceDateRegex(), text)),
            DueDate = NormaliseDate(FirstGroup(DueDateRegex(), text)),
            Vendor = GuessVendor(text),
            Currency = DetectCurrency(text),
            Subtotal = ToDouble(FirstGroup(SubtotalRegex(), text)),
            Tax = SumTax(text),
            Total = ToDouble(FirstGroup(TotalRegex(), text)),
            Emails = EmailRegex().Matches(text).Select(m => m.Value).Distinct().OrderBy(x => x).ToList(),
            Phones = PhoneRegex().Matches(text).Select(m => m.Value.Trim()).Distinct().OrderBy(x => x).ToList(),
            Gstin = FirstMatch(GstinRegex(), text),
            Pan = FirstMatch(PanRegex(), text),
            LineItems = ExtractLineItems(text)
        };
    }

    // --- Helpers -----------------------------------------------------------

    private static string? FirstGroup(Regex regex, string text)
    {
        var m = regex.Match(text);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static string? FirstMatch(Regex regex, string text)
    {
        var m = regex.Match(text);
        return m.Success ? m.Value : null;
    }

    private static double? ToDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return double.TryParse(value.Replace(",", string.Empty),
            NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    private static string? NormaliseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string[] formats =
        {
            "d/M/yyyy", "d-M-yyyy", "d/M/yy", "d-M-yy",
            "yyyy/M/d", "yyyy-M-d", "M/d/yyyy", "M-d-yyyy"
        };
        return DateTime.TryParseExact(raw.Trim(), formats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var dt)
            ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : raw;
    }

    private static string DetectDocumentType(string text)
    {
        var lower = text.ToLowerInvariant();
        if (lower.Contains("tax invoice")) return "Tax Invoice";
        if (lower.Contains("invoice")) return "Invoice";
        if (lower.Contains("receipt")) return "Receipt";
        if (lower.Contains("purchase order") || lower.Contains("p.o.")) return "Purchase Order";
        return "Document";
    }

    private static string? GuessVendor(string text)
    {
        foreach (var line in text.Split('\n'))
        {
            var cleaned = line.Trim();
            if (cleaned.Length == 0) continue;
            if (cleaned.StartsWith("tax invoice", StringComparison.OrdinalIgnoreCase) ||
                cleaned.StartsWith("invoice", StringComparison.OrdinalIgnoreCase)) continue;
            return cleaned == cleaned.ToUpperInvariant()
                ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cleaned.ToLowerInvariant())
                : cleaned;
        }
        return null;
    }

    private static string? DetectCurrency(string text)
    {
        var m = CurrencyRegex().Match(text);
        if (!m.Success) return null;
        var token = m.Value.ToLowerInvariant().TrimEnd('.');
        return token switch
        {
            "₹" or "rs" or "inr" => "INR",
            "$" or "usd" => "USD",
            "€" or "eur" => "EUR",
            "£" or "gbp" => "GBP",
            _ => null
        };
    }

    private double? SumTax(string text)
    {
        var values = TaxRegex().Matches(text)
            .Select(m => ToDouble(m.Groups[1].Value))
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();
        return values.Count > 0 ? Math.Round(values.Sum(), 2) : null;
    }

    private List<LineItem> ExtractLineItems(string text)
    {
        var items = new List<LineItem>();
        foreach (Match m in LineItemRegex().Matches(text))
        {
            items.Add(new LineItem
            {
                Description = m.Groups["desc"].Value.Trim(),
                Qty = int.TryParse(m.Groups["qty"].Value, out var q) ? q : null,
                Rate = ToDouble(m.Groups["rate"].Value),
                Amount = ToDouble(m.Groups["amount"].Value)
            });
        }
        return items;
    }

    // --- Compiled patterns -------------------------------------------------

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?:(?:\+91|91|0)[\s-]?)?[6-9]\d{9}\b")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\b\d{2}[A-Z]{5}\d{4}[A-Z][A-Z\d]Z[A-Z\d]\b")]
    private static partial Regex GstinRegex();

    [GeneratedRegex(@"\b[A-Z]{5}\d{4}[A-Z]\b")]
    private static partial Regex PanRegex();

    [GeneratedRegex(@"(?:invoice|bill|inv|document)\b\s*(?:(?:number|no\.?|#|num)\b\s*)?[:#-]\s*([A-Z0-9][A-Z0-9\-/]{2,})",
        RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceNumberRegex();

    [GeneratedRegex(@"(?:invoice\s*date|date\s*of\s*invoice|date)\s*[:#-]?\s*(\d{1,2}[/-]\d{1,2}[/-]\d{2,4}|\d{4}[/-]\d{1,2}[/-]\d{1,2})",
        RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceDateRegex();

    [GeneratedRegex(@"due\s*date\s*[:#-]?\s*(\d{1,2}[/-]\d{1,2}[/-]\d{2,4}|\d{4}[/-]\d{1,2}[/-]\d{1,2})",
        RegexOptions.IgnoreCase)]
    private static partial Regex DueDateRegex();

    [GeneratedRegex(@"sub\s*total\s*[:#-]?\s*(?:INR|Rs\.?|₹)?\s*([\d,]+(?:\.\d{1,2})?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex SubtotalRegex();

    [GeneratedRegex(@"(?<!sub)\btotal\s*[:#-]?\s*(?:INR|Rs\.?|₹)?\s*([\d,]+(?:\.\d{1,2})?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex TotalRegex();

    [GeneratedRegex(@"(?:tax|gst|cgst|sgst|igst|vat)\s*(?:\([^)]*\))?\s*[:#-]?\s*(?:INR|Rs\.?|₹)?\s*([\d,]+(?:\.\d{1,2})?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex TaxRegex();

    [GeneratedRegex(@"(INR|Rs\.?|₹|USD|\$|EUR|€|GBP|£)", RegexOptions.IgnoreCase)]
    private static partial Regex CurrencyRegex();

    [GeneratedRegex(@"^(?<desc>[A-Za-z][A-Za-z0-9 .,&()/-]+?)\s{2,}(?<qty>\d+)\s+(?<rate>[\d,]+(?:\.\d{1,2})?)\s+(?<amount>[\d,]+(?:\.\d{1,2})?)\s*$",
        RegexOptions.Multiline)]
    private static partial Regex LineItemRegex();
}
