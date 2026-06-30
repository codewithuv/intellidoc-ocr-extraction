# IntelliDoc — Intelligent OCR &amp; Document Data Extraction (ASP.NET Core)

[![CI](https://github.com/codewithuv/intellidoc-ocr-extraction/actions/workflows/ci.yml/badge.svg)](https://github.com/codewithuv/intellidoc-ocr-extraction/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-239120.svg?logo=c-sharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Tests](https://img.shields.io/badge/tests-12%20passing-brightgreen.svg)](tests/IntelliDoc.Tests)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](#-contributing)

IntelliDoc is an end-to-end **Intelligent Document Processing (IDP)** system built with
**ASP.NET Core**. It takes an image or PDF of a document (invoice, receipt, bill, etc.),
runs **OCR** to read the text, and then uses a **rule-based extraction engine** to pull
out structured fields such as invoice number, dates, vendor, totals, taxes, emails, phone
numbers and Indian **GSTIN / PAN** identifiers.

It ships with a **Minimal API** backend, a clean **web UI**, **sample OCR + extraction
results**, automated **xUnit tests**, and **GitHub Actions CI** — making it a complete
major project that can be demoed without any paid cloud services.

> 💡 **No Tesseract language data? No problem.** IntelliDoc includes a built-in
> *sample mode* that serves bundled OCR output, so the full pipeline and UI work
> out-of-the-box for a demo even before you download the Tesseract `tessdata` files.

> 🔬 **Related R&D:** see [**Embedding Grounding (PoC)**](https://github.com/codewithuv/embedding-grounding-poc)
> — a companion experiment that uses text embeddings + cosine similarity to *validate*
> whether each extracted field is actually supported by the OCR source text.

---

## 📑 Table of Contents

- [Features](#-features)
- [Demo / How It Works](#-demo--how-it-works)
- [Architecture](#️-architecture)
- [Project Structure](#-project-structure)
- [Quick Start](#-quick-start)
- [API Reference](#-api-reference)
- [Running Tests](#-running-tests)
- [Tech Stack](#-tech-stack)
- [Roadmap](#️-roadmap--future-scope)
- [Contributing](#-contributing)
- [Author](#-author)
- [License](#-license)

---

## ✨ Features

- 📤 Upload an image (`.png`, `.jpg`) / PDF / `.txt` and get structured JSON back.
- 🔍 **OCR** powered by the Tesseract engine (`Tesseract` NuGet) with graceful fallback.
- 🧠 **Rule-based extraction engine** (compiled `[GeneratedRegex]`) for:
  - Invoice / document number
  - Dates (multiple formats, normalised to ISO `yyyy-MM-dd`)
  - Vendor / supplier name
  - Subtotal, tax (CGST + SGST summed) and total amounts
  - Emails and phone numbers
  - Indian **GSTIN** and **PAN** identifiers
  - Best-effort line items
- 🌐 **Web UI** (served from `wwwroot`) with drag-and-drop upload, live JSON viewer and a
  "Run Sample" demo button.
- 🧪 **xUnit unit + integration tests** (via `WebApplicationFactory`).
- ⚙️ **CI pipeline** (GitHub Actions) running build + tests on every push.
- 🧱 Clean, layered, dependency-injected architecture suitable for academic submission.

---

## � Demo / How It Works

1. **Open the app** and either upload a document or click **Run Sample Demo**.
2. The backend runs **OCR** on the file (or loads the bundled sample text).
3. The **extraction engine** parses the raw text into structured fields.
4. The UI displays the fields, the OCR confidence, and the full JSON response.

```text
  Upload invoice.png  ──▶  OCR  ──▶  "Invoice Number: INV-2025-00871 ..."  ──▶  Extraction
                                                                              │
                                                                              ▼
     { "invoice_number": "INV-2025-00871", "total": 53100.0, "gstin": "09ABCDE1234F1Z5", ... }
```

> 📸 *Tip: add a screenshot or GIF of the running UI here once you deploy — e.g.*
> `![IntelliDoc UI](docs/screenshot.png)` *— it makes the repo far more attractive on GitHub.*

---

## �🏗️ Architecture

```
        ┌──────────────┐     ┌────────────────────┐     ┌──────────────────┐
Upload  │   Frontend   │ --> │  ASP.NET Core API  │ --> │   OCR Engine     │
image/  │ (wwwroot SPA)│     │   /api/extract     │     │ (Tesseract /     │
 PDF    └──────────────┘     └─────────┬──────────┘     │  sample fallback)│
                                       │                └────────┬─────────┘
                                       │                         │ raw text
                                       v                         v
                              ┌────────────────┐       ┌──────────────────┐
                JSON result   │  DocumentPipeline │ <-- │ Extraction Engine│
                  <-----------│  (orchestrator)   │     │ (GeneratedRegex) │
                              └────────────────┘       └──────────────────┘
```

See [docs/architecture.md](docs/architecture.md) for a detailed breakdown.

---

## 📁 Project Structure

```
IntelliDoc/
├── IntelliDoc.sln
├── src/
│   └── IntelliDoc.Api/
│       ├── Program.cs                 # Minimal API + DI + endpoints
│       ├── Models/                    # DTOs (ExtractedFields, ExtractionResponse, ...)
│       ├── Services/
│       │   ├── IOcrEngine.cs / TesseractOcrEngine.cs
│       │   ├── IExtractionEngine.cs / RuleBasedExtractionEngine.cs
│       │   └── IDocumentPipeline.cs / DocumentPipeline.cs
│       ├── Samples/                   # Bundled sample OCR text + JSON
│       └── wwwroot/                   # index.html, style.css, app.js
├── tests/
│   └── IntelliDoc.Tests/
│       ├── ExtractionEngineTests.cs   # Unit tests for the rules
│       └── PipelineApiTests.cs        # Integration tests via WebApplicationFactory
├── samples/                           # Reference sample extraction result
├── docs/architecture.md
├── .github/workflows/ci.yml
├── LICENSE
└── README.md
```

---

## 🚀 Quick Start

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)

### Run

```powershell
git clone https://github.com/codewithuv/intellidoc-ocr-extraction.git
cd intellidoc-ocr-extraction/IntelliDoc

dotnet run --project src/IntelliDoc.Api
```

Then open the URL printed in the console (e.g. **http://localhost:5xxx**) in your browser,
and click **Run Sample Demo** — or upload your own document.

### (Optional) Enable real OCR on your own images

The `Tesseract` engine needs language data:

1. Download `eng.traineddata` from
   [tessdata](https://github.com/tesseract-ocr/tessdata) (or `tessdata_fast`).
2. Place it in a `tessdata/` folder, then point the app to it via either:
   - the `TESSDATA_PREFIX` environment variable, **or**
   - `appsettings.json`:
     ```json
     { "Ocr": { "TessDataPath": "C:\\path\\to\\tessdata", "Language": "eng" } }
     ```

If the data is missing, IntelliDoc automatically falls back to **sample mode**.

---

## 🌐 API Reference

| Method | Path           | Purpose                                |
|--------|----------------|----------------------------------------|
| GET    | `/api/health`  | Liveness probe                         |
| GET    | `/api/sample`  | Run pipeline on bundled sample doc     |
| POST   | `/api/extract` | Upload a document and extract fields   |

**Example `GET /api/sample` response:**

```json
{
  "source": "sample",
  "ocr": { "engine": "sample", "confidence": 0.94, "language": "eng", "page_count": 1 },
  "fields": {
    "document_type": "Tax Invoice",
    "invoice_number": "INV-2025-00871",
    "invoice_date": "2025-05-14",
    "vendor": "Acme Technologies Pvt Ltd",
    "subtotal": 45000.0,
    "tax": 8100.0,
    "total": 53100.0,
    "currency": "INR",
    "emails": ["billing@acmetech.in"],
    "phones": ["+91 9876543210"],
    "gstin": "09ABCDE1234F1Z5",
    "pan": "ABCDE1234F"
  }
}
```

---

## 🧪 Running Tests

```powershell
dotnet test
```

---

## 🧰 Tech Stack

| Layer        | Technology                                   |
|--------------|----------------------------------------------|
| Backend      | C#, ASP.NET Core (Minimal API), .NET 10       |
| OCR          | Tesseract (`Tesseract` NuGet)                |
| Extraction   | Compiled `[GeneratedRegex]` rule engine      |
| Frontend     | HTML5, CSS3, Vanilla JavaScript              |
| Testing / CI | xUnit, WebApplicationFactory, GitHub Actions |

---

## 🗺️ Roadmap / Future Scope

- [ ] PDF rasterisation (e.g. PDFium / Docnet) before OCR.
- [ ] ML-based extraction (Azure AI Document Intelligence / ML.NET).
- [ ] Bounding-box visualisation using Tesseract layout data.
- [ ] Export results to CSV / Excel.
- [ ] Dockerfile + container deployment.

---

## 🤝 Contributing

Contributions are welcome! To propose a change:

1. **Fork** the repository and create a feature branch:
   ```bash
   git checkout -b feature/my-improvement
   ```
2. Make your changes and ensure the build and tests pass:
   ```bash
   dotnet build && dotnet test
   ```
3. **Commit** with a clear message and **open a Pull Request** describing your change.

For larger features, please open an issue first to discuss the approach.

---

## 👤 Author

**Utkarsh Gupta**

- GitHub: [@codewithuv](https://github.com/codewithuv)
- LinkedIn: [Utkarsh Gupta](https://www.linkedin.com/in/utkarsh-gupta-2005oct10/)

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
