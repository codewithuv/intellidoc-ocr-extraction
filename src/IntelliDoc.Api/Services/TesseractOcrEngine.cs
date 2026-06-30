using System.Text.Json;
using Tesseract;

namespace IntelliDoc.Api.Services;

/// <summary>
/// OCR engine backed by Tesseract, with a graceful fall back to a bundled sample
/// result when the Tesseract <c>tessdata</c> language files are not available.
/// This keeps the whole pipeline demoable on any machine.
/// </summary>
public class TesseractOcrEngine : IOcrEngine
{
    private readonly string _samplesDir;
    private readonly string _tessDataPath;
    private readonly string _language;
    private readonly ILogger<TesseractOcrEngine> _logger;

    public TesseractOcrEngine(IWebHostEnvironment env, IConfiguration config,
        ILogger<TesseractOcrEngine> logger)
    {
        _logger = logger;
        _samplesDir = Path.Combine(env.ContentRootPath, "Samples");
        _language = config["Ocr:Language"] ?? "eng";

        // tessdata can be provided via configuration, the TESSDATA_PREFIX env var,
        // or a local ./tessdata folder next to the app.
        _tessDataPath = config["Ocr:TessDataPath"]
            ?? Environment.GetEnvironmentVariable("TESSDATA_PREFIX")
            ?? Path.Combine(env.ContentRootPath, "tessdata");
    }

    public OcrResult RecognizeImage(byte[] imageBytes)
    {
        var trainedData = Path.Combine(_tessDataPath, $"{_language}.traineddata");
        if (!File.Exists(trainedData))
        {
            return LoadSample(
                $"Tesseract language data not found at '{trainedData}'. Returned bundled sample result.");
        }

        try
        {
            using var engine = new TesseractEngine(_tessDataPath, _language, EngineMode.Default);
            using var img = Pix.LoadFromMemory(imageBytes);
            using var page = engine.Process(img);

            return new OcrResult
            {
                Text = page.GetText().Trim(),
                Engine = "tesseract",
                Confidence = page.GetMeanConfidence(),
                Language = _language,
                PageCount = 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tesseract OCR failed; falling back to sample result.");
            return LoadSample($"OCR failed ({ex.Message}); returned bundled sample result.");
        }
    }

    public OcrResult FromText(string text) => new()
    {
        Text = text.Trim(),
        Engine = "text",
        Confidence = 1.0,
        Language = _language
    };

    public OcrResult Sample() => LoadSample(null);

    private OcrResult LoadSample(string? warning)
    {
        var file = Path.Combine(_samplesDir, "sample_ocr_result.json");
        var json = File.ReadAllText(file);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var result = new OcrResult
        {
            Text = root.GetProperty("text").GetString() ?? string.Empty,
            Engine = "sample",
            Confidence = root.TryGetProperty("confidence", out var c) ? c.GetDouble() : 0.0,
            Language = root.TryGetProperty("language", out var l) ? l.GetString() ?? _language : _language,
            PageCount = root.TryGetProperty("page_count", out var p) ? p.GetInt32() : 1
        };
        if (warning is not null)
        {
            result.Warnings.Add(warning);
        }
        return result;
    }
}
