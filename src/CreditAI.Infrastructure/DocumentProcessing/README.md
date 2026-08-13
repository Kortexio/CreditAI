# Document Processing - OCR + AI Parsing

Automatic document processing system for CreditAI.

## Components

### TesseractOcrService
Extracts text from PDFs and images using Tesseract OCR (open-source).

- **Input:** PDF, PNG, JPG, TIFF, BMP
- **Output:** Extracted text + confidence
- **Technology:** Tesseract 5.x, PdfSharpCore, ImageSharp
- **On-premise:** 100% local, no cloud

### LlmDocumentParsingService
Intelligent text parsing using OpenAI-compatible LLM.

- **Input:** Raw text + data source + segment
- **Output:** Structured fields (JSON)
- **Technology:** OpenAI-compatible LLM (Qwen 3.5)
- **On-premise:** 100% local, regulatory compliance

## API Usage

```bash
# Process complete document (OCR + Parsing)
POST /api/documents/{requestId}/process
  - file: document.pdf
  - sourceKey: "Citius"
  - segment: "Sme"

# Text extraction only
POST /api/documents/extract-text
  - file: document.pdf
```

## Supported Sources

Any source configured in `ManualDataEntryPolicy`:
- CRC / CIRBE (regulatory)
- Citius (judicial)
- World-Check (AML)
- Yapily (Open Banking)
- Orbis / SABI (financial)
- Moody's EDF
- ESG

## Configuration

### Tesseract
Requires separate installation and `tessdata/` with Portuguese language.

**Windows:** `choco install tesseract`  
**Linux:** `apt-get install tesseract-ocr tesseract-ocr-por`  
**Docker:** See `docs/document-processing.md`

### LLM (OpenAI-compatible)
Uses CreditAI `Llm:*` configuration:

```json
{
  "Llm": {
    "Enabled": true,
    "BaseUrl": "http://localhost:8000",
    "Model": "qwen3.5:9b"
  }
}
```

## Flow

```
Upload → OCR → Raw text → LLM Parsing → Structured fields → Manual entry
```

## Limitations

- Max 10 MB per file
- Requires manual review (confidence < 100%)
- Handwritten documents: low accuracy
- Encrypted PDFs: not supported

## Documentation

See `docs/document-processing.md` for complete details.
