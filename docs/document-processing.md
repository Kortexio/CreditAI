# Document Processing (OCR + AI)

## Overview

CreditAI has an integrated **OCR (Optical Character Recognition)** and **intelligent document parsing** system that allows analysts to upload PDF or image documents and automatically extract structured data to fill manual entry forms.

## Architecture

### Components

1. **DocumentsController** (`/api/documents`)
   - REST endpoints for document upload and processing
   - File format and size validation

2. **TesseractOcrService** (`IDocumentOcrService`)
   - Text extraction from PDFs and images using Tesseract OCR
   - Support for multiple formats: PDF, PNG, JPG, JPEG, TIFF, BMP
   - Image preprocessing for better accuracy

3. **LlmDocumentParsingService** (`IDocumentParsingService`)
   - Intelligent parsing via OpenAI-compatible LLM (`INarrativeLlmClient` → `POST /v1/chat/completions`)
   - Structured field extraction based on `ManualDataEntryPolicy` definitions
   - On-premise LLM host or ContextMemory gateway

### Processing Flow

```
Document Upload (PDF/Image)
        ↓
[TesseractOcrService]
  - Text extraction (OCR)
  - Image preprocessing
        ↓
    Raw text
        ↓
[LlmDocumentParsingService]
  - Local LLM analyzes text
  - Identifies relevant fields
  - Extracts structured values
        ↓
Structured Fields (JSON)
        ↓
Integration with manual entry
```

## User Interface (UI)

### Document Upload Page

**Path:** `/requests/{requestId}/upload-document`

**Features:**

1. **Data source selection**
   - BDP CRC (Central Credit Register)
   - Citius (Portugal judicial data)
   - World-Check (AML sanctions)
   - Moody's EDF (Default risk)
   - ESG Ratings (Environmental/social ratings)

2. **Document upload**
   - Supported formats: PDF, JPG, PNG, TIFF
   - Maximum size: 10MB
   - Real-time progress (OCR → Parsing → Review)

3. **Extracted data review**
   - Extracted text visualization (OCR)
   - AI-extracted field editing
   - Mandatory justification
   - Submission to manual entry

4. **Manual Data Entry Integration**
   - Direct access button on manual data page
   - Link in main navigation menu

### Access

- **Via Menu:** Operations → Upload documents
- **Via Manual Data:** "Upload document (OCR + AI)" button on manual entry page

## API Endpoints

### POST /api/documents/{requestId:guid}/process

Processes a complete document (OCR + Parsing).

**Request:**
- `requestId`: Credit request GUID
- `file`: File (PDF or image)
- `sourceKey`: Data source (e.g., "CRC", "Citius", "WorldCheck")
- `segment`: Applicant segment (e.g., "Sme", "Corporate", "Consumer")

**Response:**
```json
{
  "success": true,
  "sourceKey": "Citius",
  "extractedText": "Portal CITIUS - Process Query...",
  "extractedFields": {
    "insolvency_proceedings_count": "0",
    "active_enforcement_count": "1",
    "total_debt_amount_eur": "15000",
    "has_criminal_records": "false"
  },
  "errorMessage": null,
  "ocrConfidence": 0.95,
  "parsingConfidence": 1.0
}
```

**Example cURL:**
```bash
curl -X POST "https://api.creditai.pt/api/documents/12345678-1234-1234-1234-123456789012/process" \
  -H "Authorization: Bearer <token>" \
  -F "file=@citius_consulta.pdf" \
  -F "sourceKey=Citius" \
  -F "segment=Sme"
```

### POST /api/documents/extract-text

Extracts only text from document (OCR without parsing).

**Request:**
- `file`: File (PDF or image)

**Response:**
```json
{
  "success": true,
  "extractedText": "Central Credit Register\nDate: 04/06/2026...",
  "errorMessage": null,
  "confidence": 0.92
}
```

## Supported Formats

| Format | Extension | Notes |
|--------|-----------|-------|
| PDF | `.pdf` | Recommended for official documents |
| PNG | `.png` | Good quality for screenshots |
| JPEG | `.jpg`, `.jpeg` | Compressed, may reduce OCR accuracy |
| TIFF | `.tiff`, `.tif` | High quality, ideal for scans |
| BMP | `.bmp` | Uncompressed, large file size |

**Limits:**
- Maximum size: 10 MB per file
- Recommended resolution: minimum 300 DPI for best OCR

## Supported Data Sources

The system can extract fields from any source configured in `ManualDataEntryPolicy`:

### CRC / CIRBE (Regulatory)
- `has_active_incidents`: Active incidents
- `active_contracts`: Active contracts

### Citius (Judicial)
- `insolvency_proceedings_count`: Insolvency proceedings
- `active_enforcement_count`: Active enforcements
- `total_debt_amount_eur`: Total debt amount
- `has_criminal_records`: Criminal records

### World-Check (AML)
- `sanctions_hit`: Sanctions list match
- `pep_flag`: Politically exposed person

### Yapily (Open Banking)
- `monthly_net_income`: Monthly net income
- `income_stability_index`: Stability index
- `avg_balance_90d`: 90-day average balance

### Orbis / SABI (Financial)
- `turnover_meur`: Turnover
- `ebitda_margin`: EBITDA margin
- `net_worth_ratio`: Net worth ratio
- `current_ratio`: Current ratio

### Moody's EDF
- `probability_of_default`: EDF
- `lgd_estimate`: Estimated LGD

### ESG
- `esg_risk_score`: ESG risk score
- `climate_risk_score`: Climate risk

## Configuration

### Tesseract (OCR)

Tesseract requires language data files (`tessdata`).

**Windows Installation:**
```powershell
# Via Chocolatey
choco install tesseract

# Or manual download from: https://github.com/UB-Mannheim/tesseract/wiki
```

**Linux Installation:**
```bash
sudo apt-get install tesseract-ocr
sudo apt-get install tesseract-ocr-por  # Portuguese
```

**Docker:**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0
RUN apt-get update && apt-get install -y \
    tesseract-ocr \
    tesseract-ocr-por \
    && rm -rf /var/lib/apt/lists/*
```

**Tesseract data path:**

By default, the service searches in `tessdata/`. To change:

```csharp
// DependencyInjection.cs
services.AddScoped<IDocumentOcrService>(_ => new TesseractOcrService("/usr/share/tesseract-ocr/5/tessdata"));
```

### LLM (OpenAI-compatible)

Parsing uses the same `Llm:*` / ContextMemory client as narrative AI:

```json
{
  "Llm": {
    "Enabled": true,
    "BaseUrl": "http://localhost:8000",
    "Model": "qwen3.5:9b",
    "Temperature": 0.1
  }
}
```

See [LLM_OPENAI_COMPATIBLE.md](LLM_OPENAI_COMPATIBLE.md).

## Integration with Manual Entry

Extracted data can be submitted directly to the manual entry system:

```bash
# 1. Upload and process document
curl -X POST "/api/documents/{requestId}/process" \
  -F "file=@document.pdf" \
  -F "sourceKey=Citius" \
  -F "segment=Sme"

# 2. Review extracted fields (UI/analyst)

# 3. Submit to system
curl -X POST "/api/manual-data/{requestId}/submit" \
  -H "Content-Type: application/json" \
  -d '{
    "sourceKey": "Citius",
    "enteredBy": "analyst@example.pt",
    "justification": "Automatically extracted via OCR - manual review completed",
    "values": {
      "insolvency_proceedings_count": "0",
      "active_enforcement_count": "1",
      "total_debt_amount_eur": "15000"
    }
  }'
```

## Best Practices

### Document Quality
1. **Minimum resolution:** 300 DPI for scanned documents
2. **Contrast:** Dark text on light background
3. **Orientation:** Documents in correct position (not rotated)
4. **Format:** Prefer native PDF over scanned PDFs

### Data Validation
1. **Always review:** Extracted data should be reviewed by analyst
2. **Low confidence:** If `ocrConfidence < 0.7` or `parsingConfidence < 0.5`, review carefully
3. **Critical fields:** Regulatory incidents and monetary values must always be manually validated

### Performance
1. **Size:** Documents < 5 MB process faster
2. **Pages:** PDFs with < 10 pages are ideal
3. **Concurrency:** Recommended concurrent upload limit: 5

## Audit and Compliance

All document processing is audited:

1. **Captured metadata:**
   - Original file (name, size, hash)
   - Upload timestamp
   - Responsible analyst
   - OCR and parsing confidence

2. **Traceability:**
   - Extracted text is stored
   - LLM-identified fields are logged
   - Mandatory manual entry justification

3. **Compliance:**
   - On-premise OCR + OpenAI-compatible LLM (Tesseract + `Llm:*` / CM)
   - No data sent to cloud
   - GDPR and banking regulation compliance

## Limitations

1. **OCR:**
   - Accuracy depends on document quality
   - Handwritten documents have low success rate
   - Complex tables may not be extracted correctly

2. **Parsing:**
   - Local LLM may not recognize very specific formats
   - Non-Portuguese documents may have lower accuracy
   - Very long documents (>10 pages) may exceed LLM context

3. **Unsupported formats:**
   - Word/Excel (convert to PDF first)
   - Images with heavy watermarks
   - Encrypted/protected documents

## Troubleshooting

### Error: "Tesseract not found"
**Solution:** Install Tesseract and ensure `tessdata/` is accessible.

### Error: "No text extracted"
**Possible causes:**
- Encrypted PDF
- Low quality image
- Blank document

**Solution:** Check document quality, try converting to high-resolution PNG.

### Low parsing confidence
**Possible causes:**
- Unknown document format
- Fields missing in document
- LLM did not recognize patterns

**Solution:** Review extracted text, adjust LLM prompt if necessary, direct manual entry.

## Roadmap

- [ ] Azure Document Intelligence support (advanced OCR)
- [ ] Structured table extraction
- [ ] Signature and stamp recognition
- [ ] Automatic document type classification
- [ ] Multi-language support (ES, EN, FR)
- [ ] Blazor drag-and-drop upload interface with preview
