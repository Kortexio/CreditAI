# CreditAI - Arquitetura do Sistema

## 📊 Visão Geral em 3 Níveis

### **Nível 1: Camadas da Aplicação**

```
┌────────────────────────────────────────────────────────────┐
│                    PRESENTATION                             │
│  ┌──────────────────┐         ┌──────────────────┐        │
│  │  Blazor Server   │◄───────►│    REST API      │        │
│  │  (Interactive)   │         │  (Stateless)     │        │
│  └──────────────────┘         └──────────────────┘        │
└────────────────────────────────────────────────────────────┘
┌────────────────────────────────────────────────────────────┐
│                    APPLICATION                              │
│  Business Logic • Interfaces • DTOs • Validators           │
└────────────────────────────────────────────────────────────┘
┌────────────────────────────────────────────────────────────┐
│                  INFRASTRUCTURE                             │
│  Agents • Scoring • Integrations • Pipeline • OCR • ML     │
└────────────────────────────────────────────────────────────┘
┌────────────────────────────────────────────────────────────┐
│                     DOMAIN                                  │
│  Entities • Value Objects • Enums • Domain Rules           │
└────────────────────────────────────────────────────────────┘
┌────────────────────────────────────────────────────────────┐
│                   DATA / EXTERNAL                           │
│  PostgreSQL • Ollama • Tesseract • External APIs           │
└────────────────────────────────────────────────────────────┘
```

---

### **Nível 2: Pipeline de Decisão (Simplificado)**

```
ENTRADA → COLETA → ANÁLISE → SCORING → DECISÃO → REVISÃO → MONITOR
   │         │         │         │         │         │         │
   │         │         │         │         │         │         │
   ▼         ▼         ▼         ▼         ▼         ▼         ▼
┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐
│Pedido│ │  CRC │ │Agentes│ │  ML  │ │Regras│ │Humano│ │Early │
│Crédito│→│11 APIs│→│  IA  │→│Score │→│ F1-F5│→│Review│→│Warn  │
└──────┘ └──────┘ └──────┘ └──────┘ └──────┘ └──────┘ └──────┘
   │         │         │         │         │         │         │
   └─────────┴─────────┴─────────┴─────────┴─────────┴─────────┘
                            │
                            ▼
                    [Audit Log Imutável]
```

---

### **Nível 3: Componentes Principais**

```
┌─────────────────────────────────────────────────────────────┐
│  1. INTAKE & ORCHESTRATION                                  │
│     • CreditRequestIntakeService                            │
│     • CreditDecisionPipeline                                │
│     • IberianMarketPolicy (PT/ES routing)                   │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  2. DATA COLLECTION (13 fontes)                             │
│     Regulatório:  CRC (PT) | CIRBE (ES)                     │
│     Financial:    Orbis | SABI | Moody's EDF                │
│     Banking:      Yapily (Open Banking)                     │
│     Risk:         World-Check | ESG                         │
│     Judicial:     Citius (PT)                               │
│     Other:        IES | Creditsafe                          │
│                                                             │
│     Pattern: IDataProvider → Stub/Production + Manual       │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  3. AI AGENTS (6 especializados)                            │
│     • BehavioralCollectionAgent (CRC/CIRBE)                 │
│     • FinancialCollectionAgent (Orbis/SABI/Moody's)         │
│     • IncomeCollectionAgent (Yapily)                        │
│     • LegalStructureCollectionAgent (Company data)          │
│     • SectorMacroCollectionAgent (Economic context)         │
│     • SanctionsAmlCollectionAgent (WorldCheck/ESG/Citius)   │
│                                                             │
│     Output: 50+ normalized features                         │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  4. ML SCORING ENGINE                                       │
│     • Model Registry (versioning + approval)                │
│     • ONNX Runtime OR baseline profiles                     │
│     • SHAP values (explainability)                          │
│     • Segment-specific models (Consumer/SME/Corporate)      │
│                                                             │
│     Output: Score (0-1000) + PD + Rating + SHAP             │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  5. SOLVENCY ASSESSMENT (F1-F5)                             │
│     F1: High risk blocks (PD, incidents, sanctions)         │
│     F2: Income/capacity checks                              │
│     F3: Structural issues                                   │
│     F4: Market/sector risks                                 │
│     F5: Model governance (PSI, approval)                    │
│                                                             │
│     Output: APPROVE | DECLINE | REFER + justification       │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  6. NARRATIVE AI (100% on-premise)                          │
│     • Ollama (qwen3.5:9b)                                   │
│     • Temperature: 0.1 (deterministic)                      │
│     • Grounding check (anti-hallucination)                  │
│                                                             │
│     Output: 500-800 word report in Portuguese               │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  7. DOCUMENT PROCESSING (OCR + AI) - NOVO!                  │
│     • TesseractOcrService (text extraction)                 │
│     • OllamaDocumentParsingService (field extraction)       │
│     • Support: PDF, PNG, JPG, TIFF                          │
│     • 11 source types (CRC, Citius, etc.)                   │
│                                                             │
│     Upload → OCR → LLM Parse → Structured fields            │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  8. MANUAL DATA ENTRY (Fallback robusto)                    │
│     • ManualDataEntryService                                │
│     • ManualDataEntryPolicy (field definitions)             │
│     • Triggered on: API failure | empty | incomplete        │
│     • UI forms + Document upload integration                │
│                                                             │
│     Pipeline resumes after manual entry                     │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  9. AUDIT & COMPLIANCE                                      │
│     • AuditLogService (immutable hash chain)                │
│     • SHA-256 linking                                       │
│     • Every action logged                                   │
│     • F1-F5 compliance enforcement                          │
│     • Human review mandatory (MinReviewDurationMs)          │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  10. MODEL RISK MANAGEMENT (MRM)                            │
│      • ModelRegistryService (versioning)                    │
│      • ModelBacktestingService (validation)                 │
│      • ModelDriftMonitor (PSI continuous)                   │
│      • ModelPromotionGate (thresholds)                      │
│                                                             │
│      Metrics: AUC, Gini, Brier, PSI, PD calibration         │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  11. EARLY WARNING SYSTEM                                   │
│      • EarlyWarningBatchHostedService (60 min)              │
│      • Re-consult CRC/CIRBE for approved credits            │
│      • Re-score with current model                          │
│      • Detect: incidents, PD increase, PSI drift            │
│      • Alert: LOW | MEDIUM | HIGH | CRITICAL                │
│                                                             │
│      Continuous post-concession monitoring                  │
└─────────────────────────────────────────────────────────────┘
```

---

## 🔑 Princípios Arquiteturais

### **1. Clean Architecture (DDD)**
- Domain no centro (agnóstico)
- Application define contratos (interfaces)
- Infrastructure implementa (dependências externas)
- Presentation consome Application

### **2. Dependency Injection**
- Todo componente injetado via DI
- Fácil substituição (Stub ↔ Production)
- Testabilidade máxima

### **3. Pipeline Pattern**
- Fluxo unidirecional claro
- Cada fase independente
- Rollback/retry por fase
- Auditoria em cada transição

### **4. Fallback Robusto**
- API falha → Manual data entry
- LLM falha → Skip narrative
- Model unavailable → Baseline scoring
- Nunca bloqueia completamente

### **5. Compliance by Design**
- F1-F5 gates obrigatórios
- Audit log imutável (hash chain)
- Human review mandatory
- SHAP explainability sempre

### **6. 100% On-Premise**
- Ollama local (não cloud LLM)
- Tesseract local (não cloud OCR)
- PostgreSQL local
- Zero data leakage

---

## 📦 Tech Stack

| Camada | Tecnologia | Versão |
|--------|-----------|--------|
| **Runtime** | .NET | 9.0 |
| **Web UI** | Blazor Server | 9.0 |
| **API** | ASP.NET Core | 9.0 |
| **Database** | PostgreSQL | 9.0+ |
| **ORM** | Entity Framework Core | 9.0 |
| **ML Runtime** | ML.NET + ONNX | 1.21 |
| **LLM** | Ollama (qwen3.5:9b) | Local |
| **OCR** | Tesseract | 5.2 |
| **Image Processing** | ImageSharp | 3.1 |
| **PDF** | PdfSharpCore | 1.3 |
| **Charts** | ApexCharts + MudBlazor | Latest |
| **Auth** | ASP.NET Identity + Entra | 9.0 |
| **Telemetry** | App Insights (opcional) | - |

---

## 🎯 Padrões de Design Utilizados

1. **Repository Pattern** - EF Core DbContext
2. **Strategy Pattern** - IDataProvider implementations
3. **Factory Pattern** - Agent creation
4. **Observer Pattern** - Early Warning monitoring
5. **Chain of Responsibility** - Solvency rules F1-F5
6. **Builder Pattern** - Feature vector construction
7. **Facade Pattern** - CreditDecisionPipeline
8. **Template Method** - Collection agents base
9. **Singleton** - Model Registry
10. **Dependency Injection** - Todo o sistema

---

## 📈 Características de Qualidade

### **Performance**
- **Latência média:** 8.5s (pipeline completo)
- **Throughput:** 50-100 requests/hora
- **DB connection pool:** 100 connections
- **Memory:** ~512MB por instância

### **Disponibilidade**
- **Target uptime:** 99.9%
- **Failover:** Manual data entry
- **Health checks:** `/health` endpoint
- **Graceful degradation:** Stubs em dev

### **Escalabilidade**
- **Horizontal:** Stateless API (load balancer ready)
- **Vertical:** Blazor SignalR (WebSockets)
- **Database:** PostgreSQL read replicas
- **Caching:** Em memória (session state)

### **Segurança**
- **Auth:** Identity + Entra ID
- **Authorization:** Claims-based policies
- **Data at rest:** PostgreSQL encryption
- **Data in transit:** HTTPS/TLS 1.3
- **Audit:** Immutable hash chain
- **Secrets:** Azure Key Vault (production)

### **Manutenibilidade**
- **Tests:** 95 integration tests
- **Coverage:** >80% (pipeline crítico)
- **Documentation:** Docs/ folder
- **Code standards:** EditorConfig + analyzers
- **Versioning:** Semantic (Major.Minor.Patch)

### **Observabilidade**
- **Logs:** Structured (JSON)
- **Metrics:** Performance counters
- **Tracing:** Correlation IDs
- **Alerts:** Early Warning + Drift
- **Dashboards:** MudBlazor charts

---

## 🚀 Deployment

### **Development**
```bash
# Web
cd src/CreditAI.Web
dotnet run
# → http://localhost:5188

# API
cd src/CreditAI.API
dotnet run
# → https://localhost:7257
```

### **Production (Containers)**
```dockerfile
# Multi-stage build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0
RUN apt-get update && apt-get install -y \
    tesseract-ocr tesseract-ocr-por

WORKDIR /app
COPY --from=build /app .

EXPOSE 80 443
ENTRYPOINT ["dotnet", "CreditAI.API.dll"]
```

### **Database Migrations**
```bash
# Create migration
dotnet ef migrations add MigrationName -p src/CreditAI.Infrastructure

# Apply to database
dotnet ef database update -p src/CreditAI.Infrastructure
```

---

## 📚 Documentação Adicional

- **[Pipeline Completo](./architecture-pipeline.md)** - Detalhes técnicos de cada fase
- **[Integrações](./integrations.md)** - Configuração de data providers
- **[Document Processing](./document-processing.md)** - OCR + AI parsing
- **[Compliance F1-F5](./compliance.md)** - Regras regulatórias
- **[Model Registry](./model-registry.md)** - Gestão de modelos ML

---

## 🎓 Conceitos-Chave

### **Collection Agent**
Componente especializado que coleta e normaliza dados de uma área específica (comportamental, financeira, etc.). Implementa `ICollectionAgent`.

### **Feature Vector**
Conjunto de 50+ variáveis numéricas normalizadas que alimentam o modelo ML de scoring. Construído a partir dos dados coletados pelos agentes.

### **Solvency Rules (F1-F5)**
Gates determinísticos de compliance que avaliam riscos específicos. Bloqueiam decisões automáticas se ativados.

### **Manual Data Entry**
Sistema de fallback que permite entrada manual de dados quando integrações API falham. Mantém pipeline sempre funcional.

### **SHAP Values**
Valores de Shapley que explicam a contribuição de cada feature para o score final. Crítico para explicabilidade e compliance.

### **Model Registry**
Sistema de versionamento e governança de modelos ML. Apenas modelos aprovados (que passam gates de qualidade) podem ser usados em produção.

### **Early Warning**
Sistema de monitoramento pós-concessão que re-avalia créditos aprovados periodicamente, detectando deterioração precoce.

### **Hash Chain Audit Log**
Log imutável onde cada entrada contém o hash da entrada anterior, garantindo integridade e detectando adulterações.

---

**CreditAI v1.0** - Sistema de Análise de Crédito com IA  
Desenvolvido com .NET 9, Blazor, PostgreSQL, Ollama (LLM local) e ML.NET
