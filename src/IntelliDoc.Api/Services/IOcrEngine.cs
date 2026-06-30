namespace IntelliDoc.Api.Services;

/// <summary>Internal result produced by an <see cref="IOcrEngine"/>.</summary>
public class OcrResult
{
    public string Text { get; set; } = string.Empty;
    public string Engine { get; set; } = "sample";
    public double Confidence { get; set; }
    public string Language { get; set; } = "eng";
    public int PageCount { get; set; } = 1;
    public List<string> Warnings { get; set; } = new();
}

/// <summary>Reads text from a document (image / pdf bytes) or plain text.</summary>
public interface IOcrEngine
{
    /// <summary>Run OCR on raw image bytes.</summary>
    OcrResult RecognizeImage(byte[] imageBytes);

    /// <summary>Wrap already-available text as an OCR result.</summary>
    OcrResult FromText(string text);

    /// <summary>Return the bundled sample OCR result.</summary>
    OcrResult Sample();
}
