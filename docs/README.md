# CreditAI - Documentação

Índice completo da documentação técnica do sistema CreditAI.

---

## 📖 Documentação Geral

### **[ARCHITECTURE.md](./ARCHITECTURE.md)** ⭐ Comece aqui!
Visão geral do sistema em 3 níveis:
- Camadas da aplicação
- Pipeline simplificado
- Componentes principais (11 módulos)
- Tech stack completo
- Padrões de design
- Características de qualidade

**Ideal para:** Desenvolvedores novos no projeto, arquitetos, tech leads

---

### **[architecture-pipeline.md](./architecture-pipeline.md)** 🔧 Documentação técnica completa
Pipeline de decisão detalhado fase por fase:
1. **INTAKE** - Recepção do pedido
2. **REGULATORY** - CRC/CIRBE
3. **EXTERNAL DATA** - 11 data providers
4. **AI AGENTS** - 6 agentes especializados
5. **FEATURE ENGINEERING** - Construção do vetor
6. **ML SCORING** - Probabilidade de default
7. **SOLVENCY** - Regras F1-F5
8. **NARRATIVE AI** - LLM local
9. **DECISION** - Consolidação e auditoria

Inclui também:
- Manual Data Entry Pipeline
- Document Processing Pipeline (OCR + AI)
- Early Warning System
- Model Risk Management
- Diagrama de estados
- Estrutura de pastas

**Ideal para:** Desenvolvedores implementando features, QA, DevOps

---

### **[pipeline-diagram.mmd](./pipeline-diagram.mmd)** 📊 Diagrama visual
Diagrama Mermaid do fluxo completo do pipeline.

**Como visualizar:**
- Copiar conteúdo para [mermaid.live](https://mermaid.live/)
- Ou usar extensão Mermaid no VS Code
- Ou GitHub/GitLab renderizam automaticamente

**Ideal para:** Apresentações, onboarding, documentação executiva

---

## 🔌 Integrações e APIs

### **[integrations.md](./integrations.md)**
Configuração de todas as integrações externas:

**Regulatório:**
- CRC (Banco de Portugal)
- CIRBE (Banco de España)

**Data Providers:**
- Yapily (Open Banking)
- Orbis / SABI (Financeiro)
- IES (Fiscal)
- Creditsafe (Crédito)
- Moody's EDF (Risco)
- ESG (Sustentabilidade)
- World-Check (AML)
- Citius (Judicial - manual only)

Inclui:
- Modos: Stub vs Production
- Configuração de segredos (Key Vault)
- Health checks
- Políticas de fallback

**Ideal para:** DevOps, configuração de ambientes

---

## 📄 Processamento de Documentos

### **[document-processing.md](./document-processing.md)** 🆕 Sistema OCR + AI
Guia completo do sistema de upload e extração automática:

**Funcionalidades:**
- Upload de PDF, PNG, JPG, TIFF
- OCR com Tesseract
- AI Parsing com Ollama
- Extração de campos estruturados
- Integração com entrada manual

**Conteúdo:**
- Arquitetura (TesseractOcrService + OllamaDocumentParsingService)
- API endpoints (`/api/documents`)
- Formatos suportados
- Fontes de dados (11 tipos)
- Configuração (Tesseract + Ollama)
- Boas práticas
- Troubleshooting

**Ideal para:** Analistas (uso), desenvolvedores (implementação)

---

## 📋 Processos e Workflows

### **Workflow: Criação de Pedido de Crédito**
1. Analista acede Web UI → Login
2. Menu "Pedidos" → "Novo Pedido"
3. Preenche formulário (requerente, montante, prazo)
4. Submete → Pipeline automático inicia
5. Se dados manuais necessários → notificação
6. Analista preenche formulário OU faz upload de documento
7. Pipeline retoma → decisão gerada
8. Supervisor revisa → aprova/rejeita
9. Audit log registado → monitoramento contínuo

### **Workflow: Upload de Documento (OCR)**
1. Analista tem documento PDF/imagem
2. API POST `/api/documents/{requestId}/process`
3. Sistema executa OCR (Tesseract)
4. LLM extrai campos (Ollama)
5. Retorna JSON com campos estruturados
6. Analista revisa campos extraídos
7. Submete para entrada manual
8. Pipeline retoma automaticamente

### **Workflow: Early Warning**
1. Crédito aprovado e concedido
2. Background job executa a cada 60 min
3. Re-consulta CRC/CIRBE
4. Re-calcula score atual
5. Detecta degradação (PSI, PD, incidents)
6. Cria alerta se necessário
7. Analista revisa alerta
8. Decide ação (monitoring contínuo)

---

## 🧪 Testing

### **Testes de Integração**
- Localização: `tests/CreditAI.IntegrationTests/`
- Total: **95 testes** (6 novos de document processing)
- Cobertura: >80% do pipeline crítico

**Principais suítes:**
- `PipelineIntegrationTests` - Pipeline end-to-end
- `IberianExpansionIntegrationTests` - CRC/CIRBE routing
- `CitiusManualDataIntegrationTests` - Dados judiciais
- `DocumentProcessingIntegrationTests` - OCR + AI parsing
- `OperationalHealthTests` - Health checks
- `ManualDataTests` - Fallback robusto

**Executar:**
```bash
dotnet test tests/CreditAI.IntegrationTests/
```

### **Testes de Arquitetura**
- Localização: `tests/CreditAI.ArchitectureTests/`
- Valida regras de dependências entre camadas
- Garante Clean Architecture

---

## 🔐 Segurança e Compliance

### **Autenticação**
- **Development:** ASP.NET Identity (local)
- **Production:** Entra ID (Azure AD)
- Roles: Analyst, Supervisor, Admin
- Policies: CreditRead, CreditWrite

### **Conformidade F1-F5**
- **F1:** High risk blocks (PD, incidents, sanctions)
- **F2:** Income/capacity validation
- **F3:** Structural checks
- **F4:** Market/sector risks
- **F5:** Model governance (PSI, approval)

### **Auditoria**
- Audit log imutável (hash chain SHA-256)
- Cada ação registada com timestamp + ator
- Export: CSV, JSON
- Integridade verificável

### **Privacy**
- 100% on-premise (Ollama + Tesseract)
- Zero data leakage para cloud
- GDPR compliant
- Tenant isolation (RLS PostgreSQL)

---

## 🛠️ Operações

### **Deployment**

**Development:**
```bash
dotnet run --project src/CreditAI.Web
dotnet run --project src/CreditAI.API
```

**Production (Docker):**
```bash
docker build -t creditai-api -f Dockerfile.api .
docker build -t creditai-web -f Dockerfile.web .
docker compose up -d
```

### **Migrations**
```bash
# Criar nova migration
dotnet ef migrations add MigrationName \
  -p src/CreditAI.Infrastructure \
  -s src/CreditAI.API

# Aplicar ao banco
dotnet ef database update \
  -p src/CreditAI.Infrastructure \
  -s src/CreditAI.API
```

### **Health Checks**
```bash
# API
curl https://localhost:7257/health

# Integrations
curl https://localhost:7257/api/ops/health
```

### **Logs**
- Structured logging (JSON)
- Application Insights (opcional)
- Correlation IDs para tracing

---

## 📊 Dashboards e Métricas

### **Web UI - Dashboards**
- **Home:** KPIs gerais, alertas, requests recentes
- **Requests:** Lista de pedidos, filtros, status
- **Manual Data:** Fila de dados pendentes
- **Model Registry:** Modelos por segmento, backtesting
- **Risk Dashboard:** PSI, drift, early warnings
- **Audit Log:** Pesquisa, export

### **Métricas-Chave**
- **Pipeline:** Latência média, throughput, success rate
- **ML Models:** AUC, Gini, Brier, PSI
- **Data Quality:** Completeness, freshness
- **Early Warning:** Alertas por severity
- **Manual Data:** Taxa de fallback, tempo de resolução

---

## 🆘 Troubleshooting

### **Problema: Pipeline bloqueia em dados manuais**
**Causa:** API integration falhou  
**Solução:** Analista preenche formulário manual ou faz upload de documento

### **Problema: OCR não extrai texto**
**Causa:** Documento encriptado ou baixa qualidade  
**Solução:** Converter para PNG de alta resolução, verificar qualidade

### **Problema: LLM não reconhece campos**
**Causa:** Formato de documento desconhecido  
**Solução:** Entrada manual direta, ajustar prompt se necessário

### **Problema: Score inconsistente**
**Causa:** Modelo desatualizado ou drift  
**Solução:** Verificar Model Registry, backtesting, PSI

### **Problema: Early Warning não dispara**
**Causa:** Background job não está rodando  
**Solução:** Verificar logs do `EarlyWarningBatchHostedService`

---

## 📚 Referências Técnicas

### **Clean Architecture**
- [The Clean Architecture - Uncle Bob](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- Domain-Driven Design (DDD)

### **Machine Learning**
- [SHAP (SHapley Additive exPlanations)](https://github.com/slundberg/shap)
- ONNX Runtime
- ML.NET

### **Compliance**
- Banco de Portugal - Instrução 32/2018
- EBA Guidelines on ML/AI
- Basel III - Credit Risk

### **Frameworks**
- [.NET 9 Documentation](https://learn.microsoft.com/en-us/dotnet/)
- [Blazor Server](https://learn.microsoft.com/en-us/aspnet/core/blazor/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)

### **AI/ML Stack**
- [Ollama](https://ollama.ai/) - Local LLM runner
- [Tesseract OCR](https://github.com/tesseract-ocr/tesseract)
- [ImageSharp](https://sixlabors.com/products/imagesharp/)

---

## 🗺️ Roadmap

### **Em Produção**
- ✅ Pipeline completo de decisão
- ✅ 11 integrações (Stub + Production modes)
- ✅ 6 Agentes IA
- ✅ ML Scoring + SHAP
- ✅ Manual data entry
- ✅ OCR + AI document parsing
- ✅ Early Warning System
- ✅ Model Risk Management
- ✅ Audit log imutável

### **Próximos Releases**
- 🔄 Azure Document Intelligence (OCR avançado)
- 🔄 Extração de tabelas estruturadas
- 🔄 Classificação automática de documentos
- 🔄 Interface Blazor para upload drag-and-drop
- 🔄 Multi-idioma (ES, EN, FR)
- 🔄 Reconhecimento de assinaturas
- 🔄 Dashboard executivo (BI)
- 🔄 API webhooks para integrações externas

---

## 💬 Contribuindo

Antes de contribuir, leia:
1. **[ARCHITECTURE.md](./ARCHITECTURE.md)** - Entender o sistema
2. **[architecture-pipeline.md](./architecture-pipeline.md)** - Detalhes técnicos
3. Código existente - Seguir padrões estabelecidos
4. Testes - Criar testes para novas features

**Pull Requests:**
- Seguir Clean Architecture
- Adicionar testes de integração
- Atualizar documentação relevante
- Seguir convenções .NET (EditorConfig)

---

## 📞 Suporte

- **Issues:** Criar issue no repositório
- **Documentação:** Consultar docs/ folder
- **Logs:** Verificar Application Insights ou logs locais
- **Health:** Endpoint `/health` para status

---

**CreditAI v1.0** - Sistema de Análise de Crédito com IA  
© 2026 - Desenvolvido com .NET 9, Blazor, PostgreSQL, Ollama e ML.NET
