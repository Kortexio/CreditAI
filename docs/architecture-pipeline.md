# CreditAI - Architecture and Logical Pipeline

## 📐 Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────┐
│                        PRESENTATION LAYER                            │
├─────────────────────────────────────────────────────────────────────┤
│  ┌──────────────────────┐         ┌──────────────────────┐         │
│  │   CreditAI.Web       │         │    CreditAI.API      │         │
│  │   (Blazor Server)    │◄───────►│    (REST API)        │         │
│  │  Port: 5188          │         │  Port: 7257          │         │
│  └──────────┬───────────┘         └──────────┬───────────┘         │
└─────────────┼───────────────────────────────┼──────────────────────┘
              │                               │
              └───────────────┬───────────────┘
                              │
┌─────────────────────────────▼────────────────────────────────────────┐
│                      APPLICATION LAYER                                │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Application (Abstractions, DTOs, Interfaces)               │
│  • ICollectionAgent                • INarrativeWriter                │
│  • IScoringEngine                  • IManualDataEntryService         │
│  • ICreditDecisionPipeline         • IDocumentOcrService (NEW)       │
│  • IDocumentParsingService (NEW)   • IAuditLogService                │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      INFRASTRUCTURE LAYER                             │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Infrastructure (Concrete Implementations)                   │
│                                                                       │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐     │
│  │   Pipeline      │  │    Agents       │  │   Integrations  │     │
│  │   Orchestrator  │  │   (6 types)     │  │   (11 sources)  │     │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘     │
│                                                                       │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐     │
│  │   Scoring       │  │  Model Registry │  │   Document OCR  │     │
│  │   Engine        │  │  & Monitoring   │  │   + AI Parse    │     │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘     │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      DOMAIN LAYER                                     │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Domain (Entities, Value Objects, Enums)                    │
│  • CreditRequestEntity  • ApplicantSegment  • DecisionOutcome        │
│  • AuditLogEntity       • ApplicantMarket   • ModelRegistryEntry     │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      DATA LAYER                                       │
├───────────────────────────────────────────────────────────────────────┤
│  PostgreSQL 9.0 (localhost:5432)                                      │
│  • credit_requests              • manual_data_entries                │
│  • audit_logs (hash chain)      • model_registry_entries             │
│  • early_warning_signals        • AspNetUsers (Identity)             │
└───────────────────────────────────────────────────────────────────────┘
```

---

## 🔄 Main Pipeline - Credit Decision Pipeline

### **Phase 1: INTAKE (Request Entry)**

```
┌─────────────────────────────────────────────────────────────────┐
│  INTAKE - Credit Request Reception                             │
└─────────────────────────────────────────────────────────────────┘

Entry (UI/API)
    ↓
┌─────────────────────────────────┐
│ CreditRequestIntakeService      │
│                                 │
│ • Validates basic data          │
│ • Resolves ApplicantMarket      │
│   (IberianMarketPolicy)         │
│ • Creates CreditRequestEntity   │
│ • Persists to PostgreSQL        │
│ • Returns RequestId (GUID)      │
└─────────────────┬───────────────┘
                  │
                  ▼
        [Request ID Generated]
                  │
                  ▼
    Trigger: CreditDecisionPipeline
```

**Components:**
- `ICreditRequestIntakeService` (Interface)
- `CreditRequestIntakeService` (Implementation)
- `IberianMarketPolicy` (PT/ES market logic)
- `ApplicantMarketCodes` (enum ↔ string conversion)

**Output:** `RequestId` (GUID)

---

### **Phase 2: REGULATORY CONSULTATION**

```
┌─────────────────────────────────────────────────────────────────┐
│  REGULATORY CREDIT BUREAU - Mandatory Consultation             │
└─────────────────────────────────────────────────────────────────┘

Request ID
    ↓
┌─────────────────────────────────┐
│ ConsultRegulatoryCreditBureau   │
│                                 │
│ IF ApplicantMarket = Portugal:  │
│   → CRC (Banco de Portugal)     │
│   → IBpnetCrcClient             │
│                                 │
│ IF ApplicantMarket = Spain:     │
│   → CIRBE (Banco de España)     │
│   → ICirbeGateway               │
│                                 │
│ Mode: Stub | Production         │
└─────────────────┬───────────────┘
                  │
        ┌─────────┴─────────┐
        │                   │
    [Success]          [Failure]
        │                   │
        ▼                   ▼
CrcConsultationResult  ManualDataRequired
    (incidents)          (CRC/CIRBE)
        │
        ▼
[Pipeline Continues]
```

**Components:**
- `IBpnetCrcClient` (Portugal)
- `ICirbeGateway` (Spain)
- `StubCrcClient` / `BpnetCrcClient`
- `StubCirbeGateway` / `BdeCirbeGateway`
- `IManualDataEntryService` (Fallback)

**Output:** `CrcConsultationResult?` or `ManualDataRequiredException`

---

### **Phase 3: EXTERNAL DATA COLLECTION**

```
┌─────────────────────────────────────────────────────────────────┐
│  EXTERNAL DATA PROVIDERS - Parallel Collection (11 sources)    │
└─────────────────────────────────────────────────────────────────┘

CrcConsultationResult
    ↓
┌──────────────────────────────────────────────────────────────┐
│  For each configured IDataProvider:                           │
│                                                               │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐         │
│  │  Yapily     │  │  Orbis      │  │  SABI       │         │
│  │  (Banking)  │  │  (Financial)│  │  (Financial)│         │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘         │
│         │                │                │                  │
│  ┌──────┴──────┐  ┌──────┴──────┐  ┌──────┴──────┐         │
│  │  IES        │  │ Creditsafe  │  │ Moody's EDF │         │
│  │  (Tax)      │  │  (Credit)   │  │  (Risk)     │         │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘         │
│         │                │                │                  │
│  ┌──────┴──────┐  ┌──────┴──────┐  ┌──────┴──────┐         │
│  │  ESG        │  │ World-Check │  │  Citius     │         │
│  │  (Sustain)  │  │  (AML)      │  │  (Judicial) │         │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘         │
│         │                │                │                  │
│         └────────────────┴────────────────┘                  │
│                          │                                    │
└──────────────────────────┼────────────────────────────────────┘
                           │
                ┌──────────┴──────────┐
                │                     │
            [Success]             [Failure/Empty]
                │                     │
                ▼                     ▼
    Dictionary<string,          ManualDataRequired
    IReadOnlyDictionary         (specific SourceKey)
    <string, double>>
    (ProviderMetricsBySource)
```

**IDataProvider Pattern:**
```csharp
public interface IDataProvider
{
    string ProviderName { get; }
    Task<DataProviderResult> FetchAsync(string subjectRef, CancellationToken ct);
    Task<bool> HealthCheckAsync(CancellationToken ct);
}
```

**Fallback Policy:**
- If `success == false` → `RecordFailureAsync` → Manual Data Required
- If `metrics.Count == 0` → `RecordEmptyAsync` → Manual Data Required
- If required fields missing → `RecordIncompleteAsync` → Manual Data Required

**Components:**
- 11 `IDataProvider` implementations (Stub + Production)
- `ManualDataEntryPolicy` (Field definitions per source)
- `IntegrationServiceCollectionExtensions` (DI registration)

**Output:** `ProviderMetricsBySource` (Dictionary) or exception

---

### **Phase 4: AI AGENT ORCHESTRATION**

```
┌─────────────────────────────────────────────────────────────────┐
│  COLLECTION AGENTS - Normalization and Feature Engineering     │
└─────────────────────────────────────────────────────────────────┘

CRC + ProviderMetrics
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ICollectionAgentOrchestrator                                 │
│                                                               │
│  Collection Context:                                          │
│  • RequestId, Segment, Amount, Term, Purpose                  │
│  • RegulatoryCreditResult (CRC/CIRBE)                         │
│  • ProviderMetricsBySource (11 sources)                       │
└───────────────────────┬──────────────────────────────────────┘
                        │
        ┌───────────────┼───────────────┐
        │               │               │
        ▼               ▼               ▼
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│ Behavioral   │ │ Financial    │ │ Income       │
│ Agent        │ │ Agent        │ │ Agent        │
│              │ │              │ │              │
│ • CRC data   │ │ • Orbis      │ │ • Yapily     │
│ • Incidents  │ │ • SABI       │ │ • Stability  │
│ • Contracts  │ │ • Moody's EDF│ │ • Net income │
└──────┬───────┘ └──────┬───────┘ └──────┬───────┘
       │                │                │
       ▼                ▼                ▼
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│ Legal        │ │ Sector/Macro │ │ Sanctions    │
│ Structure    │ │ Agent        │ │ AML Agent    │
│ Agent        │ │              │ │              │
│ • Entity     │ │ • Industry   │ │ • World-Check│
│ • Ownership  │ │ • Economic   │ │ • ESG        │
│              │ │ • Context    │ │ • Citius     │
└──────┬───────┘ └──────┬───────┘ └──────┬───────┘
       │                │                │
       └────────────────┼────────────────┘
                        │
                        ▼
            ┌────────────────────────┐
            │ CollectionOrchestrator │
            │                        │
            │ • Merge fields         │
            │ • Calculate quality    │
            │ • Aggregate sources    │
            └───────────┬────────────┘
                        │
                        ▼
        AgentCollectionResult
        • MergedFields (50+ features)
        • AggregateDataQuality
        • Sources used
        • Flags
```

**Each Agent:**
- Receives `CollectionContext`
- Normalizes data from its specialty
- Returns `AgentData` with standardized fields
- Calculates data quality (0.0-1.0)
- Adds flags if necessary

**Output:** `AgentCollectionResult` with 50+ normalized features

---

### **Phase 5: FEATURE ENGINEERING AND MAPPING**

```
┌─────────────────────────────────────────────────────────────────┐
│  FEATURE VECTOR CONSTRUCTION - 50+ Features                    │
└─────────────────────────────────────────────────────────────────┘

MergedFields (from agents) + ProviderMetrics
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ProviderMetricsFeatureMapper.Apply()                        │
│                                                               │
│  1. Base features (agents): 30-40 fields                      │
│  2. Provider-specific metrics:                                │
│     • moodys_edf_pd → probability_of_default                  │
│     • esg_risk_score → esg_overall_score                      │
│     • orbis_turnover_meur → turnover_millions                 │
│     • sabi_current_ratio → liquidity_ratio                    │
│                                                               │
│  3. Derived features:                                         │
│     • debt_service_coverage                                   │
│     • leverage_ratio                                          │
│     • credit_utilization                                      │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
        Feature Vector (Dictionary<string, double>)
        Example: 52 features total
```

**Mapping by Segment:**
- **Consumer:** ~25 features (income, stability, CRC)
- **SME:** ~45 features (financial, behavioral, sector)
- **Corporate:** ~52 features (full suite + Moody's + ESG)

**Output:** Complete feature vector

---

### **Phase 6: SCORING (Machine Learning)**

```
┌─────────────────────────────────────────────────────────────────┐
│  ML SCORING ENGINE - Probability of Default                    │
└─────────────────────────────────────────────────────────────────┘

Feature Vector + Segment
    ↓
┌──────────────────────────────────────────────────────────────┐
│  IScoringEngine                                               │
│                                                               │
│  1. Model Registry Lookup                                     │
│     • SELECT approved model for segment                       │
│     • Version, AUC, Gini, Brier score                         │
│                                                               │
│  2. Score Computation                                         │
│     IF OnnxEnabled:                                           │
│       → ONNX Runtime (ML.NET export)                          │
│     ELSE:                                                     │
│       → SegmentScoringProfiles (baseline)                     │
│                                                               │
│  3. PD Calculation                                            │
│     • Base PD from model                                      │
│     • Moody's EDF adjustment (if available)                   │
│     • Calibration curve                                       │
│                                                               │
│  4. SHAP Values (Explainability)                              │
│     • Top 5 positive features                                 │
│     • Top 5 negative features                                 │
│     • Feature importance                                      │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
            ScoringEngineResult
            • Score (0-1000)
            • PD_12m (probability)
            • SuggestedRating (AAA-D)
            • ShapValues
            • ModelVersion
```

**PD Formula (SME/Corporate):**
```
Base_PD = sigmoid(score_logit)
If Moody's EDF available:
  Final_PD = 0.7 * Base_PD + 0.3 * Moodys_PD
Else:
  Final_PD = Base_PD
```

**Output:** `ScoringEngineResult`

---

### **Phase 7: SOLVENCY ASSESSMENT**

```
┌─────────────────────────────────────────────────────────────────┐
│  DETERMINISTIC RULES - F1-F5 Compliance Gates                  │
└─────────────────────────────────────────────────────────────────┘

ScoringResult + CRC + Features
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ISolvencyAssessor (DeterministicSolvencyAssessor)           │
│                                                               │
│  Rules per Phase (F1-F5):                                     │
│                                                               │
│  F1 - High Risk Block                                         │
│    • PD_12m > MaxPd12mConsumer (0.12)                         │
│    • CRC active incidents > 0                                 │
│    • World-Check sanctions hit                                │
│    → Outcome: DECLINE (automatic)                             │
│                                                               │
│  F2 - Income/Capacity                                         │
│    • Debt service coverage < 1.2                              │
│    • Income stability < 0.5                                   │
│    → Outcome: REFER                                           │
│                                                               │
│  F3 - Structural                                              │
│    • Legal structure issues                                   │
│    • Ownership opacity                                        │
│    → Outcome: REFER                                           │
│                                                               │
│  F4 - Market/Sector                                           │
│    • High-risk sector (gambling, crypto)                      │
│    • Economic downturn in sector                              │
│    → Outcome: REFER                                           │
│                                                               │
│  F5 - Regulatory/MRM                                          │
│    • Model drift detected (PSI > 0.25)                        │
│    • Model not approved for segment                           │
│    → Outcome: REFER                                           │
│                                                               │
│  If no rules triggered:                                       │
│    → Outcome: APPROVE                                         │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
            SolvencyDecision
            • Outcome: APPROVE/DECLINE/REFER
            • Activated rules
            • Justification
```

**Output:** `SolvencyDecision`

---

### **Phase 8: AI NARRATIVE (Local LLM)**

```
┌─────────────────────────────────────────────────────────────────┐
│  NARRATIVE GENERATION - Natural Language Report                │
└─────────────────────────────────────────────────────────────────┘

All Pipeline Data
    ↓
┌──────────────────────────────────────────────────────────────┐
│  INarrativeWriter (GuardedNarrativeWriter)                   │
│                                                               │
│  1. Construct Prompt                                          │
│     System: "Senior credit analyst..."                        │
│     User: Structured data (JSON)                              │
│                                                               │
│  2. Call OpenAI-compatible LLM (/v1/chat/completions)         │
│     → Model: qwen3.5:9b                                       │
│     → Temperature: 0.1 (deterministic)                        │
│     → Max retries: 1                                          │
│                                                               │
│  3. Grounding Check                                           │
│     • Numeric validation                                      │
│     • Fact consistency                                        │
│     • Hallucination detection                                 │
│                                                               │
│  4. Generate Narrative                                        │
│     • Summary (2-3 paragraphs)                                │
│     • Key strengths                                           │
│     • Key risks                                               │
│     • Recommendation                                          │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
            NarrativeLlmResponse
            • Content (Markdown)
            • ModelVersion
            • Grounded: true/false
```

**Security:**
- On-premise via OpenAI-compatible API (vLLM/CM)
- No data sent to cloud
- Grounding check to prevent hallucinations

**Output:** Text narrative (500-800 words)

---

### **Phase 9: FINAL DECISION AND AUDIT**

```
┌─────────────────────────────────────────────────────────────────┐
│  DECISION SNAPSHOT - Consolidation and Persistence             │
└─────────────────────────────────────────────────────────────────┘

All Results
    ↓
┌──────────────────────────────────────────────────────────────┐
│  CreditDecisionSnapshot                                       │
│                                                               │
│  • RequestId (GUID)                                           │
│  • DecisionOutcome (APPROVE/DECLINE/REFER)                    │
│  • Score (0-1000)                                             │
│  • PD_12m (0.0-1.0)                                           │
│  • SuggestedRating (AAA-D)                                    │
│  • ActivatedRules (F1-F5)                                     │
│  • Narrative (Markdown)                                       │
│  • ShapValues (Top 10)                                        │
│  • CollectedSources (list)                                    │
│  • DataQuality (0.0-1.0)                                      │
│  • ProcessingTimeMs                                           │
│  • ModelVersion                                               │
│  • Timestamp                                                  │
└───────────────────────┬──────────────────────────────────────┘
                        │
        ┌───────────────┼───────────────┐
        │               │               │
        ▼               ▼               ▼
┌──────────────┐ ┌──────────────┐ ┌──────────────┐
│ Update       │ │ Audit Log    │ │ Return to    │
│ Request      │ │ (Hash Chain) │ │ Analyst      │
│ Status       │ │              │ │              │
│              │ │ • Immutable  │ │ • Review UI  │
│ PENDING →    │ │ • SHA-256    │ │ • Explanation│
│ DECIDED      │ │ • Prev hash  │ │ • SHAP       │
└──────────────┘ └──────────────┘ └──────────────┘
```

**Audit Log Entry:**
```json
{
  "id": "uuid",
  "request_id": "uuid",
  "event_type": "DECISION_GENERATED",
  "actor": "SYSTEM",
  "timestamp": "2026-06-04T19:00:00Z",
  "snapshot": { ... },
  "previous_hash": "sha256...",
  "current_hash": "sha256..."
}
```

**Output:** `CreditDecisionSnapshot` + Audit trail

---

## 🔀 Parallel and Asynchronous Processes

### **1. Manual Data Entry Pipeline**

```
API/Integration Failure
    ↓
┌──────────────────────────────────────────────────────────────┐
│  Manual Data Entry Workflow                                   │
│                                                               │
│  1. Detect Failure/Empty/Incomplete                           │
│     • IDataProvider.FetchAsync() fails                        │
│     • OR metrics.Count == 0                                   │
│     • OR required fields missing                              │
│                                                               │
│  2. Record in manual_data_entries                             │
│     • RequestId                                               │
│     • SourceKey (CRC, Citius, etc.)                           │
│     • Status: PENDING                                         │
│     • Reason: "API_FAILURE" | "EMPTY" | "INCOMPLETE"          │
│                                                               │
│  3. Notify Analyst                                            │
│     • Dashboard: "X pending manual data"                      │
│     • Email (optional)                                        │
│                                                               │
│  4. Analyst Workflow:                                         │
│     a) View form (ManualDataEntryPolicy.FieldDefinitions)     │
│     b) Option 1: Fill form manually                           │
│     c) Option 2: Upload document (PDF/Image)                  │
│        → OCR (Tesseract)                                      │
│        → AI Parse (OpenAI-compatible /v1)                     │
│        → Extract fields                                       │
│     d) Review extracted/entered data                          │
│     e) Submit with justification                              │
│                                                               │
│  5. Update Entry                                              │
│     • Status: PENDING → RESOLVED                              │
│     • Values: {...}                                           │
│     • SubmittedBy: analyst email                              │
│     • Justification: text                                     │
│                                                               │
│  6. Resume Pipeline                                           │
│     • BuildDecisionSnapshotAsync(requestId)                   │
│     • Uses manual data where available                        │
│     • Complete decision                                       │
└──────────────────────────────────────────────────────────────┘
```

---

### **2. Document Processing Pipeline (OCR + AI)**

```
┌─────────────────────────────────────────────────────────────────┐
│  DOCUMENT PROCESSING - OCR + LLM Parsing                        │
└─────────────────────────────────────────────────────────────────┘

Upload PDF/Image
    ↓
┌──────────────────────────────────────────────────────────────┐
│  Phase 1: OCR (Optical Character Recognition)                │
│                                                               │
│  TesseractOcrService                                          │
│  1. Validate format (PDF, PNG, JPG, TIFF)                     │
│  2. Pre-process image                                         │
│     • Convert to grayscale                                    │
│     • Adjust contrast                                         │
│  3. Extract text (Tesseract)                                  │
│     • Language: Portuguese                                    │
│     • Confidence score                                        │
│  4. Return OcrResult                                          │
│     • ExtractedText                                           │
│     • Confidence (0.0-1.0)                                    │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
            Raw Text (unstructured)
                        │
┌───────────────────────┴──────────────────────────────────────┐
│  Phase 2: AI Parsing (Intelligent Field Extraction)          │
│                                                               │
│  LlmDocumentParsingService                                 │
│  1. Build context-aware prompt                                │
│     System: Field definitions for SourceKey                   │
│     User: Extracted text                                      │
│                                                               │
│  2. Call OpenAI-compatible LLM                                │
│     • Model: qwen3.5:9b                                       │
│     • Temperature: 0.1                                        │
│     • Request: Extract specific fields as JSON                │
│                                                               │
│  3. Parse LLM response                                        │
│     • Extract JSON from response                              │
│     • Map to field definitions                                │
│     • Validate data types                                     │
│                                                               │
│  4. Calculate confidence                                      │
│     • Required fields found / Total required                  │
│     • Confidence = extraction_rate                            │
│                                                               │
│  5. Return DocumentParsingResult                              │
│     • ExtractedFields (Dictionary)                            │
│     • Confidence (0.0-1.0)                                    │
└───────────────────────┬──────────────────────────────────────┘
                        │
                        ▼
        Structured Fields (JSON)
                        │
                        ▼
        Manual Data Entry Form
        (pre-filled for review)
```

**Supported Sources:** CRC, CIRBE, Citius, World-Check, Yapily, Orbis, SABI, IES, Creditsafe, Moody's, ESG

---

### **3. Early Warning System (Post-Approval Monitoring)**

```
┌─────────────────────────────────────────────────────────────────┐
│  EARLY WARNING - Continuous Post-Approval Monitoring           │
└─────────────────────────────────────────────────────────────────┘

Background Job (Timer: 60 min)
    ↓
┌──────────────────────────────────────────────────────────────┐
│  EarlyWarningBatchHostedService                               │
│                                                               │
│  1. Query Decided Requests (last 90 days)                     │
│     • Status = APPROVED                                       │
│     • CreatedAt >= now() - 90 days                            │
│     • Limit: 25 per batch                                     │
│                                                               │
│  2. For each request:                                         │
│     a) Re-consult CRC/CIRBE                                   │
│        → New incidents?                                       │
│        → Increased exposure?                                  │
│                                                               │
│     b) Re-score with current model                            │
│        → Score degradation?                                   │
│        → PD increase > 20%?                                   │
│                                                               │
│     c) Check Moody's EDF (if available)                       │
│        → EDF increase?                                        │
│                                                               │
│     d) Calculate PSI (Population Stability Index)             │
│        → Feature distribution drift?                          │
│        → PSI > 0.25 = alert                                   │
│                                                               │
│  3. Detect Signals                                            │
│     IF any condition triggered:                               │
│       • Create early_warning_signal entry                     │
│       • Severity: LOW | MEDIUM | HIGH | CRITICAL              │
│       • Reason: specific trigger                              │
│       • Notify analyst                                        │
│                                                               │
│  4. Dashboard Update                                          │
│     • "X early warning alerts"                                │
│     • Priority queue for review                               │
└──────────────────────────────────────────────────────────────┘
```

**Alert Types:**
- `NEW_CRC_INCIDENT` - New incident in CRC
- `SCORE_DEGRADATION` - Score dropped >10%
- `PD_INCREASE` - PD increased >20%
- `MOODY_DOWNGRADE` - Moody's EDF rose
- `PSI_DRIFT` - Model drift detected

---

### **4. Model Risk Management (MRM) Pipeline**

```
┌─────────────────────────────────────────────────────────────────┐
│  MODEL GOVERNANCE - Registry, Backtesting, Drift Monitoring    │
└─────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│  Model Registry Workflow                                      │
│                                                               │
│  1. New Model Submission                                      │
│     • Segment: Consumer/SME/Corporate                         │
│     • Version: semantic (e.g., 2.1.0)                         │
│     • Artifacts: ONNX file + metadata                         │
│     • Metrics: AUC, Gini, Brier, PSI baseline                 │
│                                                               │
│  2. Validation (ModelCardValidator)                           │
│     • Check required metrics present                          │
│     • Validate segment assignment                             │
│     • Verify artifacts integrity                              │
│                                                               │
│  3. Backtesting (IModelBacktestingService)                    │
│     • Sample: last 100 decided requests for segment           │
│     • Re-score with new model                                 │
│     • Compare with actual outcomes                            │
│     • Calculate performance metrics                           │
│                                                               │
│  4. Promotion Gate (ModelPromotionGate)                       │
│     Check thresholds:                                         │
│     • AUC >= 0.65                                             │
│     • Gini >= 0.35                                            │
│     • Brier <= 0.25                                           │
│     • PSI <= 0.25                                             │
│     • PD calibration gap <= 0.05                              │
│                                                               │
│     IF all pass:                                              │
│       → Status: APPROVED                                      │
│     ELSE:                                                     │
│       → Status: REJECTED                                      │
│       → Reason: failed thresholds                             │
│                                                               │
│  5. Activation                                                │
│     • Set previous model → DEPRECATED                         │
│     • Set new model → APPROVED                                │
│     • Update scoring engine                                   │
└──────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│  Drift Monitoring (Continuous)                                │
│                                                               │
│  IModelDriftMonitor                                           │
│  • Runs on every new decision                                 │
│  • Sliding window: last 20 observations                       │
│  • Calculate PSI for each feature                             │
│  • Alert if PSI > PsiAlertThreshold (0.25)                    │
│  • Dashboard: drift alerts by segment                         │
└──────────────────────────────────────────────────────────────┘
```

---

## 📊 State Diagram - Credit Request

```
┌─────────────────────────────────────────────────────────────────┐
│  Credit Request State (Lifecycle)                               │
└─────────────────────────────────────────────────────────────────┘

      [CREATED]
          │
          │ Pipeline starts
          ▼
      [PENDING]
          │
          ├───► [Manual data needed?] ──► PENDING (blocked)
          │                                    │
          │                                    │ Data submitted
          │                                    ▼
          │                               [PENDING] (resumed)
          │                                    │
          ▼                                    │
      [DECIDED] ◄──────────────────────────────┘
          │
          │ Human review
          ▼
   ┌────────────┐
   │   APPROVE  │ → [APPROVED]
   │   DECLINE  │ → [DECLINED]
   │   REFER    │ → [REFERRED] → More info → [DECIDED]
   └────────────┘
          │
          │ (if APPROVED)
          ▼
    [MONITORING]
          │
          │ Early warning
          ├───► Alert → Analyst review
          │
          ▼
    [CLOSED]
```

---

## 🛠️ Cross-Cutting Components

### **1. Authentication and Authorization**

```
┌──────────────────────────────────────────────────────────────┐
│  Auth Stack                                                   │
│                                                               │
│  Development Mode:                                            │
│  • ASP.NET Identity (local DB)                                │
│  • Users: AspNetUsers table                                   │
│  • Roles: Analyst, Supervisor, Admin                          │
│  • Seed: admin@creditai.local                                 │
│                                                               │
│  Production Mode (Entra):                                     │
│  • OpenID Connect                                             │
│  • Azure AD / Entra ID                                        │
│  • Claims-based authorization                                 │
│  • Policies: CreditRead, CreditWrite, etc.                    │
└──────────────────────────────────────────────────────────────┘
```

### **2. Tenancy (Multi-tenant Support)**

```
┌──────────────────────────────────────────────────────────────┐
│  Tenant Isolation                                             │
│                                                               │
│  Options:                                                     │
│  1. EF Core Tenant Filter (Application-level)                │
│     • Global query filter on tenant_id                        │
│     • Automatic filtering                                     │
│                                                               │
│  2. PostgreSQL Row-Level Security (Database-level)            │
│     • RLS policy: tenant_id = current_setting('app.tenant')   │
│     • Enforced at DB level                                    │
│                                                               │
│  Header: X-Tenant-Id (GUID)                                   │
│  Middleware: TenantHeaderMiddleware                           │
└──────────────────────────────────────────────────────────────┘
```

### **3. Telemetry and Observability**

```
┌──────────────────────────────────────────────────────────────┐
│  Observability Stack                                          │
│                                                               │
│  • Application Insights (optional)                            │
│  • Structured logging (ILogger)                               │
│  • Performance counters                                       │
│  • Health checks (/health endpoint)                           │
│  • Request tracing (correlation IDs)                          │
└──────────────────────────────────────────────────────────────┘
```

---

## 🗂️ Folder Structure

```
CreditAI/
├── src/
│   ├── CreditAI.API/                  # REST API (Controllers)
│   ├── CreditAI.Web/                  # Blazor Server UI
│   ├── CreditAI.Application/          # Business logic abstractions
│   ├── CreditAI.Domain/               # Entities, Value Objects
│   └── CreditAI.Infrastructure/       # Implementations
│       ├── Agents/                    # 6 Collection Agents
│       ├── Integrations/              # 11 Data Providers
│       ├── Pipeline/                  # Decision Pipeline
│       ├── Scoring/                   # ML Scoring Engine
│       ├── Narrative/                 # LLM Integration
│       ├── DocumentProcessing/        # OCR + AI Parse (NEW)
│       ├── ManualData/                # Manual Entry Service
│       ├── ModelRegistry/             # MRM Components
│       ├── Monitoring/                # Early Warning
│       └── Persistence/               # EF Core + Migrations
├── tests/
│   ├── CreditAI.IntegrationTests/     # 95 tests
│   └── CreditAI.ArchitectureTests/    # Architecture validation
├── docs/
│   ├── architecture-pipeline.md       # This document
│   ├── integrations.md                # Integrations guide
│   ├── document-processing.md         # OCR + AI docs
│   └── compliance.md                  # F1-F5 compliance
└── payload-sample-duplicates.json     # Test data
```

---

## 🎯 Complete Flow Summary

```
1. INTAKE → Request created
2. REGULATORY → CRC/CIRBE consulted
3. EXTERNAL DATA → 11 parallel sources
   ├─ Success: continues
   └─ Failure: manual data required
4. AGENTS → 6 agents normalize
5. FEATURES → 50+ features constructed
6. SCORING → ML calculates PD + rating
7. SOLVENCY → F1-F5 rules evaluate
8. NARRATIVE → LLM generates report
9. DECISION → Consolidated snapshot
10. AUDIT → Immutable hash chain
11. REVIEW → Human approves/rejects
12. MONITORING → Continuous early warning
```

**Total time:** 5-15 seconds (automatic) + human review

---

## 📈 KPIs and Metrics

```
Pipeline Performance:
• Throughput: ~50-100 requests/hour
• Success rate: >95% (with manual fallback)
• Avg processing time: 8.5 seconds
• Manual data rate: ~15% of requests

Model Performance:
• Consumer: AUC 0.72, Gini 0.44
• SME: AUC 0.68, Gini 0.36
• Corporate: AUC 0.70, Gini 0.40

System Health:
• API uptime: 99.9%
• DB connections: pool of 100
• Memory: ~512MB per instance
• CPU: <30% avg usage
```

---

**This document defines the complete logical architecture of CreditAI.**  
For specific implementation details, refer to the technical docs by component.
