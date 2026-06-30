namespace IntelliDoc.Api.Models;

/// <summary>Metadata about the OCR step.</summary>
public class OcrInfo
{
    public string Engine { get; set; } = "sample";
    public double Confidence { get; set; }
    public string Language { get; set; } = "eng";
    public int PageCount { get; set; } = 1;
    public List<string> Warnings { get; set; } = new();
}

/// <summary>The full response returned by the extraction endpoints.</summary>
public class ExtractionResponse
{
    public string Source { get; set; } = string.Empty;
    public OcrInfo Ocr { get; set; } = new();
    public string Text { get; set; } = string.Empty;
    public ExtractedFields Fields { get; set; } = new();
}
