# User Interface (UI) Updates - CreditAI

## Date: 2026-06-04

## Summary

This document describes the updates made to the CreditAI application user interface (UI) to fix identified gaps and add missing features.

---

## ✅ 1. Request Creation Form - COMPLETE

### Location
**Page:** `/requests` (`src/CreditAI.Web/Pages/Requests.razor`)

### Added Fields

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| **Market** | `ApplicantMarket` (enum) | ✅ Yes | Portugal or Spain - routing to CIRBE |
| **Applicant name** | `string` | ✅ Yes | Company or individual name |
| **NIF/CIF** | `string` | ✅ Yes | Tax identification (PT: 9 digits, ES: letter + 8 digits) |
| **Subject type** | `SubjectType` (enum) | ✅ Yes | Natural (individual) or Company |
| **Collateral description** | `string` | ❌ No | Mortgage, pledge, guarantee, etc. |

### Implemented Validations

1. **Applicant name:** Cannot be empty
2. **NIF/CIF:** Required and used for PT/ES routing
3. **Market:** Defines conditional integrations (CIRBE for Spain)

### Updated API Client

- `CreateCreditRequestAsync` method now sends all required fields
- Added parameters: `subjectTaxId`, `applicantMarket`

---

## ✅ 2. Document Upload (OCR + AI) - NEW!

### Location
**Page:** `/requests/{requestId}/upload-document` (`src/CreditAI.Web/Pages/DocumentUpload.razor`)

### Features

#### Step 1: Data Source Selection
Dropdown with the following options:
- **BDP CRC** - Central Credit Register
- **Citius** - Portugal judicial data
- **World-Check** - AML sanctions
- **Moody's EDF** - Default risk
- **ESG Ratings** - Environmental/social ratings

#### Step 2: Document Upload
- **Supported formats:** PDF, JPG, PNG, TIFF
- **Maximum size:** 10MB
- **Validation:** Extension and size verified before upload

#### Step 3: OCR (Text Extraction)
- **Technology:** Tesseract OCR
- **Output:** Extracted raw text
- **Confidence:** Accuracy metric (0-100%)
- **Visualization:** Option to show/hide extracted text

#### Step 4: AI Parsing
- **Technology:** OpenAI-compatible LLM (`Llm:*` / ContextMemory)
- **Extracted fields:** Based on `ManualDataEntryPolicy`
- **Editable:** Analyst can correct values before submitting

#### Step 5: Submission
- **Mandatory justification:** Audit and compliance
- **Integration:** Data submitted via `/api/manual-data` endpoint
- **Result:** Same structure as manual entry

### Access Points

1. **Main menu:** "Upload documents"
2. **Manual Data Page:** "Upload document (OCR + AI)" button

### User Experience

```
1. Analyst accesses manual data page for a request
2. Clicks "Upload document (OCR + AI)"
3. Selects data source (e.g., Citius)
4. Uploads PDF or image
5. System runs OCR automatically
6. AI extracts structured fields (e.g., insolvency_proceedings_count)
7. Analyst reviews and corrects if necessary
8. Adds justification
9. Submits data
10. Can process another document or resume pipeline
```

---

## 🔧 Technical Changes

### Modified Files

#### 1. `src/CreditAI.Web/Pages/Requests.razor`
- Added fields: `SubjectName`, `SubjectTaxId`, `SubjectType`, `ApplicantMarket`, `CollateralDescription`
- Validations for required fields
- Updated form model

#### 2. `src/CreditAI.Web/Services/CreditAiApiClient.cs`
- Updated `CreateCreditRequestAsync` method with new parameters
- New `ProcessDocumentAsync` method for document upload
- Adapter for API response (`DocumentProcessingApiResult` → `ProcessDocumentResultDto`)

#### 3. `src/CreditAI.Web/Shared/NavMenu.razor`
- Link to document upload page

#### 4. `src/CreditAI.Web/Pages/ManualDataEntry.razor`
- Quick access button for document upload

### Created Files

#### 1. `src/CreditAI.Web/Pages/DocumentUpload.razor`
- Complete document upload component
- OCR + AI parsing support
- Review and submission interface

---

## 📊 Feature Coverage

### Before Updates

| Feature | Backend | API | UI |
|---------|---------|-----|-----|
| Request creation with NIF/Market | ✅ | ✅ | ❌ |
| Document upload (OCR) | ✅ | ✅ | ❌ |
| Document parsing (AI) | ✅ | ✅ | ❌ |
| Manual data entry | ✅ | ✅ | ✅ |

### After Updates

| Feature | Backend | API | UI |
|---------|---------|-----|-----|
| Request creation with NIF/Market | ✅ | ✅ | ✅ |
| Document upload (OCR) | ✅ | ✅ | ✅ |
| Document parsing (AI) | ✅ | ✅ | ✅ |
| Manual data entry | ✅ | ✅ | ✅ |

---

## ✅ Final Status

### Request Form
- ✅ All required fields implemented
- ✅ Client-side validations
- ✅ Complete API integration

### Document Upload
- ✅ Complete upload interface
- ✅ OCR with visualization
- ✅ AI parsing
- ✅ Data review and editing
- ✅ Integrated submission

### Navigation
- ✅ Updated main menu
- ✅ Direct links on manual data page
- ✅ Cohesive workflow

---

## 🚀 Next Steps (Optional)

1. **E2E Tests:** Validate complete flow of document upload → parsing → submission
2. **UX Improvements:**
   - Drag & drop for upload
   - Document preview before OCR
   - History of processed documents per request
3. **Performance:**
   - Asynchronous upload with progress bar
   - OCR results caching

---

## 📝 Notes

- All implemented features maintain GDPR compliance
- OCR and AI are on-premise (Tesseract + OpenAI-compatible LLM / ContextMemory)
- No linter errors
- Documentation updated in `docs/document-processing.md`
