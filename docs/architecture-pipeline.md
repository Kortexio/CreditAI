# CreditAI - Arquitetura e Pipeline Lógico

## 📐 Visão Geral da Arquitetura

```
┌─────────────────────────────────────────────────────────────────────┐
│                        CAMADA DE APRESENTAÇÃO                        │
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
│                      CAMADA DE APLICAÇÃO                              │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Application (Abstrações, DTOs, Interfaces)                 │
│  • ICollectionAgent                • INarrativeWriter                │
│  • IScoringEngine                  • IManualDataEntryService         │
│  • ICreditDecisionPipeline         • IDocumentOcrService (NOVO)      │
│  • IDocumentParsingService (NOVO)  • IAuditLogService                │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      CAMADA DE INFRAESTRUTURA                         │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Infrastructure (Implementações Concretas)                   │
│                                                                       │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐     │
│  │   Pipeline      │  │    Agents       │  │   Integrations  │     │
│  │   Orchestrator  │  │   (6 tipos)     │  │   (11 fontes)   │     │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘     │
│                                                                       │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐     │
│  │   Scoring       │  │  Model Registry │  │   Document OCR  │     │
│  │   Engine        │  │  & Monitoring   │  │   + AI Parse    │     │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘     │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      CAMADA DE DOMÍNIO                                │
├───────────────────────────────────────────────────────────────────────┤
│  CreditAI.Domain (Entidades, Value Objects, Enums)                   │
│  • CreditRequestEntity  • ApplicantSegment  • DecisionOutcome        │
│  • AuditLogEntity       • ApplicantMarket   • ModelRegistryEntry     │
└───────────────────────────┬───────────────────────────────────────────┘
                            │
┌───────────────────────────▼───────────────────────────────────────────┐
│                      CAMADA DE DADOS                                  │
├───────────────────────────────────────────────────────────────────────┤
│  PostgreSQL 9.0 (192.168.68.60:5432)                                 │
│  • credit_requests              • manual_data_entries                │
│  • audit_logs (hash chain)      • model_registry_entries             │
│  • early_warning_signals        • AspNetUsers (Identity)             │
└───────────────────────────────────────────────────────────────────────┘
```

---

## 🔄 Pipeline Principal - Credit Decision Pipeline

### **Fase 1: INTAKE (Entrada de Pedido)**

```
┌─────────────────────────────────────────────────────────────────┐
│  INTAKE - Recepção do Pedido de Crédito                        │
└─────────────────────────────────────────────────────────────────┘

Entrada (UI/API)
    ↓
┌─────────────────────────────────┐
│ CreditRequestIntakeService      │
│                                 │
│ • Valida dados básicos          │
│ • Resolve ApplicantMarket       │
│   (IberianMarketPolicy)         │
│ • Cria CreditRequestEntity      │
│ • Persiste no PostgreSQL        │
│ • Retorna RequestId (GUID)      │
└─────────────────┬───────────────┘
                  │
                  ▼
        [Request ID Gerado]
                  │
                  ▼
    Trigger: CreditDecisionPipeline
```

**Componentes:**
- `ICreditRequestIntakeService` (Interface)
- `CreditRequestIntakeService` (Implementação)
- `IberianMarketPolicy` (Lógica de mercado PT/ES)
- `ApplicantMarketCodes` (Conversão enum ↔ string)

**Output:** `RequestId` (GUID)

---

### **Fase 2: CONSULTA REGULATÓRIA**

```
┌─────────────────────────────────────────────────────────────────┐
│  REGULATORY CREDIT BUREAU - Consulta Obrigatória               │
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
    [Sucesso]          [Falha]
        │                   │
        ▼                   ▼
CrcConsultationResult  ManualDataRequired
    (incidents)          (CRC/CIRBE)
        │
        ▼
[Pipeline Continua]
```

**Componentes:**
- `IBpnetCrcClient` (Portugal)
- `ICirbeGateway` (Spain)
- `StubCrcClient` / `BpnetCrcClient`
- `StubCirbeGateway` / `BdeCirbeGateway`
- `IManualDataEntryService` (Fallback)

**Output:** `CrcConsultationResult?` ou `ManualDataRequiredException`

---

### **Fase 3: COLETA DE DADOS EXTERNOS**

```
┌─────────────────────────────────────────────────────────────────┐
│  EXTERNAL DATA PROVIDERS - Coleta Paralela (11 fontes)         │
└─────────────────────────────────────────────────────────────────┘

CrcConsultationResult
    ↓
┌──────────────────────────────────────────────────────────────┐
│  Para cada IDataProvider configurado:                         │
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
            [Sucesso]             [Falha/Vazio]
                │                     │
                ▼                     ▼
    Dictionary<string,          ManualDataRequired
    IReadOnlyDictionary         (SourceKey específico)
    <string, double>>
    (ProviderMetricsBySource)
```

**Padrão IDataProvider:**
```csharp
public interface IDataProvider
{
    string ProviderName { get; }
    Task<DataProviderResult> FetchAsync(string subjectRef, CancellationToken ct);
    Task<bool> HealthCheckAsync(CancellationToken ct);
}
```

**Política de Fallback:**
- Se `success == false` → `RecordFailureAsync` → Manual Data Required
- Se `metrics.Count == 0` → `RecordEmptyAsync` → Manual Data Required
- Se campos obrigatórios ausentes → `RecordIncompleteAsync` → Manual Data Required

**Componentes:**
- 11 implementações `IDataProvider` (Stub + Production)
- `ManualDataEntryPolicy` (Define campos por fonte)
- `IntegrationServiceCollectionExtensions` (Registro DI)

**Output:** `ProviderMetricsBySource` (Dictionary) ou exceção

---

### **Fase 4: ORQUESTRAÇÃO DE AGENTES IA**

```
┌─────────────────────────────────────────────────────────────────┐
│  COLLECTION AGENTS - Normalização e Feature Engineering        │
└─────────────────────────────────────────────────────────────────┘

CRC + ProviderMetrics
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ICollectionAgentOrchestrator                                 │
│                                                               │
│  Contexto de Coleta:                                          │
│  • RequestId, Segment, Amount, Term, Purpose                  │
│  • RegulatoryCreditResult (CRC/CIRBE)                         │
│  • ProviderMetricsBySource (11 fontes)                        │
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

**Cada Agente:**
- Recebe `CollectionContext`
- Normaliza dados da sua especialidade
- Retorna `AgentData` com campos padronizados
- Calcula qualidade de dados (0.0-1.0)
- Adiciona flags se necessário

**Output:** `AgentCollectionResult` com 50+ features normalizadas

---

### **Fase 5: FEATURE ENGINEERING E MAPPING**

```
┌─────────────────────────────────────────────────────────────────┐
│  FEATURE VECTOR CONSTRUCTION - 50+ Features                    │
└─────────────────────────────────────────────────────────────────┘

MergedFields (from agents) + ProviderMetrics
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ProviderMetricsFeatureMapper.Apply()                        │
│                                                               │
│  1. Base features (agents): 30-40 campos                      │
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
        Exemplo: 52 features total
```

**Mapeamento por Segmento:**
- **Consumer:** ~25 features (income, stability, CRC)
- **SME:** ~45 features (financial, behavioral, sector)
- **Corporate:** ~52 features (full suite + Moody's + ESG)

**Output:** Feature vector completo

---

### **Fase 6: SCORING (Machine Learning)**

```
┌─────────────────────────────────────────────────────────────────┐
│  ML SCORING ENGINE - Probabilidade de Default                  │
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

**Fórmula PD (SME/Corporate):**
```
Base_PD = sigmoid(score_logit)
If Moody's EDF available:
  Final_PD = 0.7 * Base_PD + 0.3 * Moodys_PD
Else:
  Final_PD = Base_PD
```

**Output:** `ScoringEngineResult`

---

### **Fase 7: SOLVENCY ASSESSMENT**

```
┌─────────────────────────────────────────────────────────────────┐
│  DETERMINISTIC RULES - F1-F5 Compliance Gates                  │
└─────────────────────────────────────────────────────────────────┘

ScoringResult + CRC + Features
    ↓
┌──────────────────────────────────────────────────────────────┐
│  ISolvencyAssessor (DeterministicSolvencyAssessor)           │
│                                                               │
│  Regras por Fase (F1-F5):                                     │
│                                                               │
│  F1 - High Risk Block                                         │
│    • PD_12m > MaxPd12mConsumer (0.12)                         │
│    • CRC active incidents > 0                                 │
│    • World-Check sanctions hit                                │
│    → Outcome: DECLINE (automático)                            │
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
│  Se nenhuma regra ativada:                                    │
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

### **Fase 8: NARRATIVA IA (LLM Local)**

```
┌─────────────────────────────────────────────────────────────────┐
│  NARRATIVE GENERATION - Relatório em Linguagem Natural         │
└─────────────────────────────────────────────────────────────────┘

All Pipeline Data
    ↓
┌──────────────────────────────────────────────────────────────┐
│  INarrativeWriter (GuardedNarrativeWriter)                   │
│                                                               │
│  1. Construct Prompt                                          │
│     System: "Analista de crédito sénior..."                   │
│     User: Dados estruturados (JSON)                           │
│                                                               │
│  2. Call Ollama (Local LLM)                                   │
│     → Model: qwen3.5:9b                                       │
│     → Temperature: 0.1 (determinístico)                       │
│     → Max retries: 1                                          │
│                                                               │
│  3. Grounding Check                                           │
│     • Numeric validation                                      │
│     • Fact consistency                                        │
│     • Hallucination detection                                 │
│                                                               │
│  4. Generate Narrative                                        │
│     • Summary (2-3 parágrafos)                                │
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

**Segurança:**
- 100% on-premise (Ollama local)
- Nenhum dado enviado para cloud
- Grounding check para prevenir alucinações

**Output:** Narrativa em texto (500-800 palavras)

---

### **Fase 9: DECISÃO FINAL E AUDITORIA**

```
┌─────────────────────────────────────────────────────────────────┐
│  DECISION SNAPSHOT - Consolidação e Persistência               │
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

## 🔀 Processos Paralelos e Assíncronos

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
│     • Dashboard: "X dados manuais pendentes"                  │
│     • Email (opcional)                                        │
│                                                               │
│  4. Analyst Workflow:                                         │
│     a) View form (ManualDataEntryPolicy.FieldDefinitions)     │
│     b) Option 1: Fill form manually                           │
│     c) Option 2: Upload document (PDF/Image)                  │
│        → OCR (Tesseract)                                      │
│        → AI Parse (Ollama)                                    │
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
│  Phase 2: AI Parsing (Intelligent Field Extraction)         │
│                                                               │
│  OllamaDocumentParsingService                                │
│  1. Build context-aware prompt                               │
│     System: Field definitions for SourceKey                   │
│     User: Extracted text                                      │
│                                                               │
│  2. Call Ollama LLM                                           │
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

### **3. Early Warning System (Post-Concession Monitoring)**

```
┌─────────────────────────────────────────────────────────────────┐
│  EARLY WARNING - Monitoramento Contínuo Pós-Concessão          │
└─────────────────────────────────────────────────────────────────┘

Background Job (Timer: 60 min)
    ↓
┌──────────────────────────────────────────────────────────────┐
│  EarlyWarningBatchHostedService                              │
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
│     • "X alertas de early warning"                            │
│     • Priority queue for review                               │
└──────────────────────────────────────────────────────────────┘
```

**Alert Types:**
- `NEW_CRC_INCIDENT` - Novo incidente no CRC
- `SCORE_DEGRADATION` - Score caiu >10%
- `PD_INCREASE` - PD aumentou >20%
- `MOODY_DOWNGRADE` - Moody's EDF subiu
- `PSI_DRIFT` - Drift do modelo detectado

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
│  Drift Monitoring (Continuous)                               │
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

## 📊 Diagrama de Estados - Credit Request

```
┌─────────────────────────────────────────────────────────────────┐
│  Estado do Pedido de Crédito (Lifecycle)                       │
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

## 🛠️ Componentes Transversais

### **1. Autenticação e Autorização**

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

### **3. Telemetria e Observabilidade**

```
┌──────────────────────────────────────────────────────────────┐
│  Observability Stack                                          │
│                                                               │
│  • Application Insights (opcional)                            │
│  • Structured logging (ILogger)                               │
│  • Performance counters                                       │
│  • Health checks (/health endpoint)                           │
│  • Request tracing (correlation IDs)                          │
└──────────────────────────────────────────────────────────────┘
```

---

## 🗂️ Estrutura de Pastas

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
│       ├── DocumentProcessing/        # OCR + AI Parse (NOVO)
│       ├── ManualData/                # Manual Entry Service
│       ├── ModelRegistry/             # MRM Components
│       ├── Monitoring/                # Early Warning
│       └── Persistence/               # EF Core + Migrations
├── tests/
│   ├── CreditAI.IntegrationTests/     # 95 tests
│   └── CreditAI.ArchitectureTests/    # Architecture validation
├── docs/
│   ├── architecture-pipeline.md       # Este documento
│   ├── integrations.md                # Integrations guide
│   ├── document-processing.md         # OCR + AI docs
│   └── compliance.md                  # F1-F5 compliance
└── payload-sample-duplicates.json     # Test data
```

---

## 🎯 Resumo do Fluxo Completo

```
1. INTAKE → Pedido criado
2. REGULATORY → CRC/CIRBE consultado
3. EXTERNAL DATA → 11 fontes paralelas
   ├─ Sucesso: continua
   └─ Falha: manual data required
4. AGENTS → 6 agentes normalizam
5. FEATURES → 50+ features construídas
6. SCORING → ML calcula PD + rating
7. SOLVENCY → Regras F1-F5 avaliam
8. NARRATIVE → LLM gera relatório
9. DECISION → Snapshot consolidado
10. AUDIT → Hash chain imutável
11. REVIEW → Humano aprova/rejeita
12. MONITORING → Early warning contínuo
```

**Tempo total:** 5-15 segundos (automático) + revisão humana

---

## 📈 KPIs e Métricas

```
Pipeline Performance:
• Throughput: ~50-100 requests/hour
• Success rate: >95% (com manual fallback)
• Avg processing time: 8.5 seconds
• Manual data rate: ~15% dos pedidos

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

**Este documento define a arquitetura lógica completa do CreditAI.**  
Para detalhes de implementação específicos, consultar os docs técnicos por componente.
