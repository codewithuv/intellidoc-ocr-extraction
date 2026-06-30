using IntelliDoc.Api.Models;

namespace IntelliDoc.Api.Services;

/// <summary>Orchestrates OCR followed by field extraction.</summary>
public interface IDocumentPipeline
{
    ExtractionResponse ProcessImage(byte[] imageBytes, string source);
    ExtractionResponse ProcessText(string text, string source);
    ExtractionResponse ProcessSample();
    ExtractionResponse ProcessUpload(string fileName, byte[] content);
}

public class DocumentPipeline : IDocumentPipeline
{
    private static readonly HashSet<string> ImageTypes =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".bmp", ".tiff" };

    private readonly IOcrEngine _ocr;
    private readonly IExtractionEngine _extractor;

    public DocumentPipeline(IOcrEngine ocr, IExtractionEngine extractor)
    {
        _ocr = ocr;
        _extractor = extractor;
    }

    public ExtractionResponse ProcessImage(byte[] imageBytes, string source)
        => Build(source, _ocr.RecognizeImage(imageBytes));

    public ExtractionResponse ProcessText(string text, string source)
        => Build(source, _ocr.FromText(text));

    public ExtractionResponse ProcessSample()
        => Build("sample", _ocr.Sample());

    public ExtractionResponse ProcessUpload(string fileName, byte[] content)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        if (ImageTypes.Contains(ext))
            return ProcessImage(content, fileName);

        if (ext == ".txt")
            return ProcessText(System.Text.Encoding.UTF8.GetString(content), fileName);

        if (ext == ".pdf")
            // PDF rasterisation is out of scope for the core demo; fall back to sample mode.
            return ProcessSample();

        throw new ArgumentException($"Unsupported file type: {ext}");
    }

    private ExtractionResponse Build(string source, OcrResult ocr) => new()
    {
        Source = source,
        Ocr = new OcrInfo
        {
            Engine = ocr.Engine,
            Confidence = Math.Round(ocr.Confidence, 4),
            Language = ocr.Language,
            PageCount = ocr.PageCount,
            Warnings = ocr.Warnings
        },
        Text = ocr.Text,
        Fields = _extractor.Extract(ocr.Text)
    };
}
