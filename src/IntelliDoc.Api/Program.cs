using System.Text.Json;
using System.Text.Json.Serialization;
using IntelliDoc.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Serialize JSON as snake_case to match the documented API contract.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
});

builder.Services.AddOpenApi();

// Application services (DI).
builder.Services.AddSingleton<IOcrEngine, TesseractOcrEngine>();
builder.Services.AddSingleton<IExtractionEngine, RuleBasedExtractionEngine>();
builder.Services.AddSingleton<IDocumentPipeline, DocumentPipeline>();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseDefaultFiles();   // serve wwwroot/index.html at "/"
app.UseStaticFiles();

// --- API endpoints ---------------------------------------------------------

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", version = "1.0.0" }))
   .WithTags("system");

app.MapGet("/api/sample", (IDocumentPipeline pipeline) =>
        Results.Ok(pipeline.ProcessSample()))
   .WithTags("extraction");

app.MapPost("/api/extract", async (IFormFile file, IDocumentPipeline pipeline) =>
{
    if (file is null || file.Length == 0)
        return Results.BadRequest(new { detail = "No file uploaded." });

    const long maxBytes = 10 * 1024 * 1024;
    if (file.Length > maxBytes)
        return Results.Json(new { detail = "File too large (max 10 MB)." }, statusCode: 413);

    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);

    try
    {
        var result = pipeline.ProcessUpload(file.FileName, ms.ToArray());
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { detail = ex.Message });
    }
})
   .WithTags("extraction")
   .DisableAntiforgery();

app.Run();

// Exposed so the integration tests can spin up the app with WebApplicationFactory.
public partial class Program { }
