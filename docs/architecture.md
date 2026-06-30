# Architecture

IntelliDoc is split into clear, single-responsibility layers and wired together with
ASP.NET Core's built-in dependency injection — important qualities for an academic
submission and for explaining the design in a viva.

## High-level flow

```mermaid
flowchart LR
    A[User] -->|uploads image/PDF/txt| B[Frontend\nwwwroot SPA]
    B -->|POST /api/extract| C[ASP.NET Core\nProgram.cs Minimal API]
    C --> D[DocumentPipeline\nServices/DocumentPipeline.cs]
    D --> E[IOcrEngine\nTesseractOcrEngine.cs]
    E -->|Tesseract or sample fallback| F[Raw Text]
    F --> G[IExtractionEngine\nRuleBasedExtractionEngine.cs]
    G --> H[Structured Fields]
    H --> C
    C -->|snake_case JSON| B
```

## Layers

### 1. Frontend (`wwwroot/`)
A dependency-free single page (`index.html`, `style.css`, `app.js`) that handles
drag-and-drop upload, calls the REST API, and renders the extracted fields plus the raw
JSON. It also has a **Run Sample Demo** button that calls `GET /api/sample`.

### 2. API layer (`Program.cs`)
A thin **Minimal API** that exposes three endpoints and contains **no business logic** —
it only validates input and delegates to the pipeline:

| Method | Path           | Purpose                              |
|--------|----------------|--------------------------------------|
| GET    | `/api/health`  | Liveness probe                       |
| GET    | `/api/sample`  | Run pipeline on bundled sample doc   |
| POST   | `/api/extract` | Upload a document and extract fields |

JSON is serialised as `snake_case` to give a clean, language-neutral API contract.

### 3. Pipeline (`Services/DocumentPipeline.cs`)
The orchestration layer. It chooses the correct handler based on the uploaded file type
and stitches OCR and extraction together into a single `ExtractionResponse`. Because it
depends only on the `IOcrEngine` and `IExtractionEngine` abstractions, it is trivial to
unit-test and to swap implementations.

### 4. OCR Engine (`Services/TesseractOcrEngine.cs`)
Implements `IOcrEngine` using the Tesseract engine. If the `tessdata` language files are
not present (or OCR throws for any reason), it **gracefully falls back** to bundled sample
output so the system always works for a demo. The `tessdata` location is resolved from
configuration, the `TESSDATA_PREFIX` environment variable, or a local `tessdata/` folder.

### 5. Extraction Engine (`Services/RuleBasedExtractionEngine.cs`)
A deterministic, explainable engine built on compiled `[GeneratedRegex]` patterns. It
turns raw text into a strongly-typed `ExtractedFields` object (invoice number, ISO dates,
totals, summed taxes, GSTIN, PAN, line items, etc.). Using source-generated regexes gives
both performance and compile-time validation of the patterns.

### 6. Models (`Models/`)
Plain DTOs (`ExtractedFields`, `LineItem`, `OcrInfo`, `ExtractionResponse`) that define
the response shape.

## Design decisions

- **Sample-mode fallback** keeps the project demoable on any machine, even without the
  native Tesseract language data installed.
- **Rule-based extraction** (instead of a black-box ML model) is fully explainable and
  easy to defend in a project evaluation.
- **Interface-driven, DI-registered services** mean each component is independently
  testable and replaceable.

## Testing strategy

- `ExtractionEngineTests` exercise the extraction rules directly (fast, no web host).
- `PipelineApiTests` boot the real app in-memory with `WebApplicationFactory<Program>` and
  hit the HTTP endpoints, validating the full request → OCR → extraction → JSON flow.

## Extending the project

- Add PDF rasterisation (PDFium / Docnet) before the OCR step.
- Swap the rule-based engine for **Azure AI Document Intelligence** or an **ML.NET** model.
- Visualise bounding boxes using Tesseract's layout/`ResultIterator` data.
- Containerise with Docker for cloud deployment.
