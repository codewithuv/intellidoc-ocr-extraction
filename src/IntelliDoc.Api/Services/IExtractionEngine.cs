using IntelliDoc.Api.Models;

namespace IntelliDoc.Api.Services;

/// <summary>Turns raw document text into structured fields.</summary>
public interface IExtractionEngine
{
    ExtractedFields Extract(string text);
}
