# Blueprint — Plataforma de Decisão de Crédito Assistida por IA

> **Versão:** 2.0 (refundação) | **Data:** Junho 2026 | **Estado:** Blueprint de referência para scaffolding (Cursor AI)
> **Proprietário:** Instituição de crédito supervisionada pelo Banco de Portugal (sistema interno)
> **Âmbito de avaliação:** Crédito misto — pessoas singulares (consumo) **e** empresas (PME/corporate)

---

## ⚠️ Nota regulatória de enquadramento (ler antes de codificar)

Este sistema **não é "homologado" pelo Banco de Portugal** enquanto produto de software. O BdP não emite certificação prévia de software de scoring. O que é juridicamente exigível é que **a instituição** demonstre, em sede de supervisão (SREP, inspeções, pedidos de informação), que o sistema cumpre:

- **Aviso do BdP n.º 3/2020** — sistema de governo e controlo interno.
- **EBA/GL/2020/06** — *Guidelines on Loan Origination and Monitoring* (aplicáveis desde 30/06/2021).
- **Model Risk Management** — validação independente de modelos (princípios EBA / lógica SR 11-7 / TRIM do BCE).
- **RGPD, em especial Art. 22** — decisões individuais automatizadas; o sistema avalia **pessoas singulares**, logo o Art. 22 aplica-se diretamente.
- **EU AI Act (Reg. 2024/1689), Anexo III §5(b)** — scoring de crédito de pessoas singulares é **sistema de alto risco**. A instituição é simultaneamente *provider* (desenvolve internamente) e *deployer*. Obrigações dos Arts. 9–17 e 26. Data de aplicação: **2 de agosto de 2026** sob o texto vigente; o *Digital Omnibus* (acordo político de maio 2026, ainda não publicado em JO) propõe diferir para **2 de dezembro de 2027**. **Planear para agosto de 2026.**
- **Lei n.º 83/2017 (AML/CFT)** — deveres de identificação, diligência e comunicação à UIF.
- **DL n.º 133/2009 + Diretiva CCD** — avaliação de solvabilidade obrigatória no crédito ao consumo.
- **Central de Responsabilidades de Crédito (CRC)** — acesso e reporte via BPnet; consulta e dever de reporte mensal.

> **Princípio inviolável deste blueprint:** o LLM **nunca** produz score, PD, limite, taxa ou decisão. O LLM apenas **redige texto explicativo** a partir de números já calculados por modelos determinísticos e validados. Qualquer violação desta fronteira é uma não-conformidade regulatória crítica.

---

## Índice

1. [Visão Geral e Princípios](#1-visão-geral-e-princípios)
2. [Decisões de Arquitetura (ADRs)](#2-decisões-de-arquitetura-adrs)
3. [Arquitetura Técnica](#3-arquitetura-técnica)
4. [Fronteira Crítica: Motor de Scoring vs. Camada de IA Generativa](#4-fronteira-crítica-motor-de-scoring-vs-camada-de-ia-generativa)
5. [Stack Tecnológico](#5-stack-tecnológico)
6. [Pipeline de Decisão de Crédito](#6-pipeline-de-decisão-de-crédito)
7. [Camada de Agentes (recolha e análise, não decisão)](#7-camada-de-agentes-recolha-e-análise-não-decisão)
8. [Motor de Scoring e Model Risk Management](#8-motor-de-scoring-e-model-risk-management)
9. [Integrações com Fontes de Dados](#9-integrações-com-fontes-de-dados)
10. [Integrações Regulatórias (BdP, UIF, CRC)](#10-integrações-regulatórias-bdp-uif-crc)
11. [Modelo de Dados](#11-modelo-de-dados)
12. [Conformidade — RGPD e Art. 22](#12-conformidade--rgpd-e-art-22)
13. [Conformidade — EU AI Act (alto risco)](#13-conformidade--eu-ai-act-alto-risco)
14. [Conformidade — AML/CFT e Solvabilidade](#14-conformidade--amlcft-e-solvabilidade)
15. [Segurança](#15-segurança)
16. [Observabilidade, Auditoria e Drift](#16-observabilidade-auditoria-e-drift)
17. [Diferenciadores Competitivos](#17-diferenciadores-competitivos)
18. [Plano de Testes](#18-plano-de-testes)
19. [Faseamento de Entrega](#19-faseamento-de-entrega)
20. [Estrutura do Repositório](#20-estrutura-do-repositório)
21. [Convenções para Cursor AI](#21-convenções-para-cursor-ai)

---

## 1. Visão Geral e Princípios

### 1.1 Objetivo

Plataforma interna do banco para **avaliação de crédito assistida por IA** com decisão final humana, cobrindo carteira mista (consumo + empresarial), conforme com o quadro prudencial e de proteção de dados aplicável a uma instituição supervisionada pelo BdP, e desenhada para ser **auditável, explicável e defensável** perante supervisor.

### 1.2 Princípios de design

- **Decisão automatizada controlada.** A IA recolhe, normaliza e calcula; o **modelo de scoring validado** produz score/PD; o **humano decide**. Nunca há aprovação totalmente automatizada de crédito a pessoa singular sem garantias do Art. 22.
- **Separação dura LLM ↔ scoring.** Modelos estatísticos validados calculam números. LLM apenas explica. Ver [secção 4](#4-fronteira-crítica-motor-de-scoring-vs-camada-de-ia-generativa).
- **Explicabilidade por design.** Cada decisão acompanha-se de razões principais (*reason codes*), contribuições por fonte (SHAP sobre o modelo, não sobre o LLM) e direito à explicação (Art. 22 RGPD).
- **Model risk management nativo.** Versionamento, validação independente, backtesting, monitorização de drift e *challenger models* fazem parte do produto, não são um anexo.
- **Auditabilidade total.** Registo imutável append-only de cada passo, com versão de modelo, fontes, inputs e output. Reproduzível.
- **Clean Architecture + API-first.** Domínio isolado de infraestrutura; interfaces antes de implementações.
- **Privacy & security by design.** Minimização, RLS por tenant/unidade, encriptação a nível de coluna para dados pessoais, residência de dados na UE.

### 1.3 Âmbito funcional (solução completa, não MVP)

| Domínio | Incluído |
|---|---|
| Sujeitos | Pessoas singulares (consumo) e empresas (PME/corporate) |
| Motor de scoring | Modelo PD validado por segmento + scorecard interpretável (não-LLM) |
| Camada IA | Agentes de recolha/normalização + LLM apenas para narrativa/explicação |
| Solvabilidade | Avaliação obrigatória (DL 133/2009) com rácios DSTI/LTI e teste de esforço |
| Decisão | Human-in-the-loop com *meaningful human review*; override registado |
| Explicabilidade | Reason codes + SHAP do modelo + dossier narrativo + explicação ao titular |
| AML/CFT | Triagem de sanções/PEP, *risk rating* de cliente, geração de comunicação UIF |
| Reporte regulatório | Integração CRC (consulta + reporte), exportações para supervisor |
| Governance de modelo | Registo de modelos, validação independente, backtesting, drift |
| Monitorização pós-concessão | *Early warning indicators* (EBA GL secção 8) |
| Multi-tenant / multi-unidade | Isolamento por unidade de negócio e perfis |

---

## 2. Decisões de Arquitetura (ADRs)

| ADR | Decisão | Racional regulatório/técnico |
|---|---|---|
| ADR-01 | LLM proibido de produzir score/PD/decisão | Art. 22 RGPD + AI Act exigem modelo validável e explicável; LLM generativo não é validável estatisticamente |
| ADR-02 | Motor de scoring = modelo estatístico interpretável (logistic/GBM com constraints monotónicas) + scorecard | Validação independente, backtesting, reason codes exigíveis pelo supervisor |
| ADR-03 | Toda decisão regista versão do modelo, dataset de treino, fontes e inputs | Rastreabilidade AI Act Art. 12 + Aviso 3/2020 |
| ADR-04 | Human-in-the-loop com *meaningful review* (não carimbo) | Art. 22(3) RGPD; humano vê dossier, pode divergir, justifica |
| ADR-05 | Pipeline determinístico e reproduzível; seeds fixas; sem aleatoriedade não-registada | Reprodutibilidade de decisões para auditoria |
| ADR-06 | CRC consultada sempre, sem cache, e com reporte mensal | Regime CRC do BdP |
| ADR-07 | Event sourcing no núcleo de decisão (append-only) | Auditoria imutável; reconstrução de estado |
| ADR-08 | Challenger models a correr em sombra | Monitorização de performance e drift (model risk) |
| ADR-09 | Feature Store versionada e point-in-time correct | Evitar *data leakage*; reprodutibilidade de treino/inferência |
| ADR-10 | Segregação de ambientes e dados de produção vs. treino | RGPD minimização + segurança |

---

## 3. Arquitetura Técnica

### 3.1 Diagrama de alto nível

```
┌──────────────────────────────────────────────────────────────────────┐
│                     Frontend (Blazor Server + MudBlazor)               │
│   [Pedido]  [Dossier+Explicação]  [Fila de revisão]  [Admin/Modelos]  │
│   [Painel de validação de modelo]  [Auditoria]  [AML alerts]          │
└───────────────────────────────┬────────────────────────────────────────┘
                                 │ HTTPS / SignalR (Entra ID, MFA, RBAC)
┌───────────────────────────────▼────────────────────────────────────────┐
│                        API Gateway (.NET 9 Web API)                     │
│        AuthN/Z · Rate limit · Idempotency · Audit middleware            │
└───┬─────────────────────────────────────────────────────────────────┬──┘
    │                                                                   │
┌───▼─────────────────────────┐                          ┌─────────────▼───┐
│  Credit Decision Pipeline    │                          │  AML/CFT Engine │
│  (orquestração determinística)│                         │  Sanções·PEP·   │
│                              │                          │  Risk rating·UIF│
│  1. Ingestão & KYC           │                          └─────────────────┘
│  2. Agentes de recolha       │
│  3. Feature assembly         │      ┌──────────────────────────────────┐
│  4. SCORING ENGINE (validado)│─────▶│  Model Registry & MRM Service     │
│  5. Solvabilidade (DSTI/LTI) │      │  versões·validação·backtest·drift │
│  6. Reason codes + SHAP      │      │  challenger shadow                │
│  7. Narrativa (LLM, só texto)│◀─────┤                                   │
│  8. Pacote de decisão        │      └──────────────────────────────────┘
└───┬──────────────────────────┘
    │                          ┌───────────────────────────────────────┐
    ├─────────────────────────▶│  Human Review (meaningful)            │
    │                          │  vê dossier · diverge · justifica     │
    │                          └───────────────────────────────────────┘
┌───▼────────────────────────────────────────────────────────────────────┐
│                       Provider Gateway (Polly: retry/CB/timeout)         │
│  CRC·BdP | Orbis·BvD | SABI | World-Check | Yapily | Creditsafe | IES   │
└───┬────────────────────────────────────────────────────────────────────┘
    │
┌───▼────────────────────────────────────────────────────────────────────┐
│  Persistência: PostgreSQL 16 (event store + read models) · Feature Store │
│  Redis (cache não-regulatório) · Blob (dossiers) · pgvector (semântico)  │
└──────────────────────────────────────────────────────────────────────────┘
```

### 3.2 Camadas (Clean Architecture)

```
Domain          → CreditRequest, Applicant(Natural|Legal), CreditScore, Decision,
                  RiskRating, SolvencyAssessment, ModelVersion, ReasonCode, AmlCase
Application      → Use cases, ports (IScoringEngine, IModelRegistry, IDataProvider,
                  INarrativeWriter, IAmlScreening, ICrcGateway), DTOs, validators
Infrastructure   → Implementações: scoring (ML.NET/ONNX), providers, EF Core,
                  LLM adapter, CRC/BPnet client, UIF goAML exporter
Presentation     → Blazor Server + Web API controllers
```

> **Regra de fronteira (a impor no `.cursorrules`):** `Domain` e `Application` não referenciam nenhum SDK de LLM, EF, Azure ou HTTP. O `IScoringEngine` e o `INarrativeWriter` são **portas distintas** e nunca a mesma implementação.

---

## 4. Fronteira Crítica: Motor de Scoring vs. Camada de IA Generativa

Esta é a secção mais importante do ponto de vista regulatório. A confusão entre as duas camadas é o erro que torna sistemas de crédito com IA não-defensáveis perante o BdP.

### 4.1 O que cada camada PODE e NÃO PODE fazer

| | Motor de Scoring (validado) | Camada IA Generativa (LLM) | Agentes de recolha |
|---|---|---|---|
| Calcular score / PD | ✅ exclusivo | ❌ proibido | ❌ |
| Calcular limite / taxa / prazo | ✅ (regras + modelo) | ❌ proibido | ❌ |
| Decidir aprovar/recusar | ❌ (propõe; humano decide) | ❌ proibido | ❌ |
| Recolher dados de fontes | ❌ | ❌ | ✅ |
| Normalizar/extrair de documentos | ❌ | ⚠️ só extração estruturada com validação | ✅ |
| Gerar reason codes | ✅ (derivados do modelo) | ❌ | ❌ |
| Escrever dossier narrativo | ❌ | ✅ (a partir de números fixos) | ❌ |
| Explicar decisão ao titular | ❌ | ✅ (texto, factual) | ❌ |

### 4.2 Contrato de fronteira (código)

```csharp
// PORTA 1 — motor de scoring (determinístico, validado, versionado)
public interface IScoringEngine
{
    string ModelVersion { get; }
    // Recebe features já montadas e devolve resultado AUDITÁVEL e REPRODUZÍVEL.
    ScoreResult Score(FeatureVector features); // sem I/O, sem LLM, sem aleatoriedade
}

public record ScoreResult(
    int    ScorePoints,          // 0–1000 mapeado de PD calibrada
    double Pd12m,                // probabilidade de default 12m, calibrada
    RiskClass RiskClass,
    IReadOnlyList<ReasonCode> ReasonCodes,      // derivados do modelo
    IReadOnlyDictionary<string,double> Shap,    // contribuições do MODELO
    string ModelVersion,
    string FeatureSnapshotHash   // hash do input para reprodutibilidade
);

// PORTA 2 — narrativa (LLM): SÓ texto, recebe números já decididos
public interface INarrativeWriter
{
    // Não recebe poder de cálculo: recebe o ScoreResult e a proposta já calculada.
    Task<string> WriteDossierAsync(ScoreResult score, CreditProposal proposal,
                                   CancellationToken ct);
}
```

> **Guard-rail técnico obrigatório:** a implementação de `INarrativeWriter` **não pode** ter acesso a `IScoringEngine`, nem a fontes de dados, nem devolver números que não estejam já presentes no `ScoreResult`/`CreditProposal`. Um teste de arquitetura (ver [secção 18](#18-plano-de-testes)) falha o build se a dependência existir.

### 4.3 Como o LLM é mantido factual

- Prompt fortemente estruturado: recebe apenas JSON de números já fixados.
- *Grounding check*: pós-processamento valida que nenhum número novo aparece no texto que não exista no input (extração numérica + comparação). Se aparecer, rejeita e regenera.
- Temperatura baixa (≤ 0.2), `top_p` baixo, sem ferramentas de cálculo, modo *non-thinking* (`/set nothink`) para output direto e previsível.
- O texto gerado é **explicação**, nunca fonte de verdade. Em caso de divergência texto↔números, os números prevalecem e o texto é marcado como inválido.
- **Nota sobre modelo local:** modelos de 8–14B alucinam mais do que modelos de fronteira. Por isso o grounding check é **obrigatório e bloqueante** (não opcional): a narrativa só é guardada com `narrative_grounded = true`. Se falhar N vezes, o dossier é entregue ao analista **sem narrativa**, apenas com os números e reason codes estruturados — nunca com texto não verificado. A qualidade do modelo nunca é a salvaguarda; o grounding check é.

---

## 5. Stack Tecnológico

### 5.1 Backend / núcleo

| Componente | Tecnologia | Justificação |
|---|---|---|
| Runtime | .NET 9 / C# 13 | Tipagem forte, ecossistema Azure, performance |
| Web API | ASP.NET Core 9 | REST + OpenAPI |
| **Motor de scoring** | **ML.NET + ONNX Runtime** (modelos treinados em Python/scikit-learn/XGBoost exportados para ONNX) | Modelo validável, interpretável, versionável; inferência determinística em .NET |
| Explicabilidade | SHAP (treino, Python) + valores embebidos no modelo ONNX / reason codes pré-computados | Contribuições por feature auditáveis |
| Orquestração de agentes | Semantic Kernel 1.x | Só para recolha/normalização e narrativa — **não** para decisão |
| LLM (narrativa, **local on-premise**) | `qwen3:14b` via Ollama (recomendado) — alternativas `qwen3.5:9b` / `qwen3:32b` consoante hardware | **Nenhuma IA em cloud.** Inferência 100% on-premise; dados pessoais nunca saem do perímetro do banco. Só escreve texto, com grounding check |
| LLM (dev/local) | `qwen3:8b` via Ollama | Desenvolvimento offline em máquinas modestas |
| Servidor de inferência | Ollama (OpenAI-compatible API em `http://localhost:11434/v1/`) em servidor dedicado com GPU | Isolado, sem egress para internet |
| ORM | EF Core 9 | Read models e configuração |
| Event store | PostgreSQL (tabelas append-only) ou Marten | Auditoria imutável + event sourcing |
| Mensagens | Azure Service Bus | Eventos de auditoria, AML, reporte assíncrono |
| Resiliência | Polly | Retry/circuit breaker/timeout no Provider Gateway |

### 5.2 Frontend

| Componente | Tecnologia |
|---|---|
| UI | Blazor Server (.NET 9) + SignalR |
| Componentes | MudBlazor (acessibilidade WCAG) |
| Auth | Microsoft Entra ID (MSAL), MFA, RBAC |
| Gráficos | ApexCharts.Blazor (score rings, SHAP, distribuições, drift) |

### 5.3 Dados e ML Ops

| Store | Tecnologia | Uso |
|---|---|---|
| Principal | PostgreSQL 16 | Event store, read models, decisões, auditoria |
| Feature Store | PostgreSQL + tabelas point-in-time (ou Feast) | Features versionadas, sem leakage |
| Model Registry | MLflow (ou tabela própria) + Blob | Versões, métricas de validação, lineage |
| Vetorial | pgvector | Pesquisa semântica de histórico/casos |
| Cache | Redis 7 | Cache de providers **não-regulatórios** (nunca CRC) |
| Blobs | Azure Blob (RA-GRS) | Dossiers PDF, documentos |
| Config | Azure App Configuration | Feature flags, parâmetros por unidade |
| Secrets | Azure Key Vault | Chaves de API, certificados (CRC/BPnet, DigitalSign) |

### 5.4 Infraestrutura

| Componente | Serviço |
|---|---|
| Hosting | Azure App Service (Linux) → escala P-series em produção |
| Treino de modelos | Azure ML (ambiente isolado de produção) |
| **Inferência LLM** | **Servidor on-premise dedicado com GPU (Ollama)** — sem qualquer chamada a serviços de IA em cloud |
| CI/CD | Azure DevOps Pipelines (YAML multi-stage + gate de validação de modelo) |
| IaC | Terraform |
| Monitorização | Application Insights + Log Analytics (retenção alinhada com obrigações legais) |
| Região | UE (West Europe / Países Baixos) — residência de dados |

### 5.5 Inferência LLM local (on-premise, sem cloud)

Toda a inferência de IA generativa é local. Nenhum dado pessoal ou de crédito é enviado para qualquer API de IA externa.

- **Modelo recomendado (produção):** `qwen3:14b` (≈9 GB Q4_K_M, ~10–12 GB VRAM) — bom equilíbrio entre qualidade de português e custo de hardware para a tarefa estreita de redação de dossier.
- **Alternativas:** `qwen3.5:9b` (mais leve, da família 3.5) ou `qwen3:32b` (~20 GB VRAM, melhor qualidade) se o hardware permitir. Validar a escolha com avaliação de qualidade de narrativa em PT-PT antes de fixar.
- **Servidor:** Ollama em servidor dedicado com GPU (ex.: RTX 3060 12 GB para 14B, ou superior para 32B), na rede interna do banco, **sem egress para a internet**.
- **API:** OpenAI-compatible em `http://<host-interno>:11434/v1/`, acedida só a partir do backend, com mTLS/segredo em Key Vault.
- **Parâmetros:** `temperature ≤ 0.2`, `top_p` baixo, `num_ctx` suficiente para o dossier, modo *non-thinking*.
- **Isolamento:** o servidor de inferência não tem acesso a fontes de dados nem à base de produção; recebe apenas o JSON de números já fixados e devolve texto.
- **Resiliência (DORA):** se o servidor de inferência estiver indisponível, o pipeline **não bloqueia a decisão** — o dossier segue sem narrativa (números + reason codes estruturados), porque o texto é acessório e não fonte de verdade.
- **Versionamento:** registar a versão/tag exata do modelo e do Modelfile usada em cada narrativa, para reprodutibilidade (campo análogo ao `model_version`, mas do LLM, separado do modelo de scoring).

---

## 6. Pipeline de Decisão de Crédito

Pipeline **determinístico e reproduzível**. Cada passo emite um evento auditável.

```
1. INTAKE          → Pedido + consentimentos RGPD + identificação do titular
2. KYC / AML       → Identificação, verificação, triagem sanções/PEP, risk rating
                     (bloqueia o pipeline se houver match positivo de sanções)
3. COLLECT         → Agentes recolhem de fontes (CRC obrigatória, sem cache)
4. FEATURES        → Feature assembly point-in-time (Feature Store), validação de qualidade
5. SCORE           → IScoringEngine: PD calibrada, score, risk class, reason codes, SHAP
6. SOLVENCY        → Avaliação de solvabilidade: DSTI, LTI, teste de esforço (taxa +stress)
                     (obrigatório no crédito ao consumo — DL 133/2009)
7. PROPOSAL        → Regras de negócio calculam limite/prazo/taxa/garantias/covenants
                     (regras determinísticas + outputs do modelo; NUNCA LLM)
8. NARRATIVE       → INarrativeWriter (LLM) escreve dossier a partir de 5–7 (grounding check)
9. PACKAGE         → Pacote de decisão completo e versionado
10. HUMAN REVIEW   → Analista vê dossier, pode divergir, justifica (meaningful review)
11. DECISION       → Registo imutável: decisão, override flag, versão de modelo, fontes
12. NOTIFY/EXPLAIN → Comunicação ao titular + direito à explicação (Art. 22)
13. CRC REPORT     → Reporte mensal à Central de Responsabilidades de Crédito
14. MONITOR        → Early warning indicators pós-concessão (EBA GL secção 8)
```

### 6.1 Regras de escalonamento obrigatório para revisão humana reforçada

- Qualquer match positivo de sanções → bloqueio + caso AML (não prossegue para crédito).
- PD acima do limite de apetite de risco da unidade.
- Divergência relevante entre modelo principal e *challenger* (> limiar configurável).
- Confiança de dados baixa (fonte regulatória indisponível, ex.: CRC falha).
- Pessoa singular com decisão potencialmente adversa → garantir intervenção humana significativa (Art. 22).
- *Reason codes* contraditórios ou *out-of-distribution* detetado pelo monitor de drift.

---

## 7. Camada de Agentes (recolha e análise, não decisão)

Os agentes **recolhem, normalizam e estruturam** dados. Não calculam score nem decidem. Cada agente devolve dados estruturados + qualidade + fontes, que alimentam a Feature Store.

```csharp
public interface ICollectionAgent
{
    string AgentName { get; }
    Segment[] SupportedSegments { get; } // NaturalPerson, SME, Corporate
    Task<AgentData> CollectAsync(CreditRequest request, CancellationToken ct);
}

public record AgentData(
    string AgentName,
    IReadOnlyDictionary<string, object> NormalizedFields, // factos, não scores
    double DataQuality,        // completude/atualidade das fontes (0–1)
    IReadOnlyList<DataSource> SourcesUsed,
    IReadOnlyList<DataFlag> Flags // ex.: incidente CRC, sem IES recente
);
```

| Agente | Recolhe (factos) | Fontes |
|---|---|---|
| Comportamental | Incidentes, utilização de linhas, DBT, PAYDEX, histórico 36m | CRC/BdP, D&B, Experian |
| Financeiro | Demonstrações, rácios, IES, cash-flow open banking | Orbis, SABI, IES via AT, Yapily |
| Estrutura legal | Grupo económico, UBOs, antiguidade societária | Orbis UBO, RNPC, Certidão Permanente |
| Sectorial/macro | Benchmarks CAE, insolvência sectorial, ciclo | INE, BdP, EUROSTAT |
| Sanções/AML | Listas OFAC/UE/ONU/HMT, PEP, processos | World-Check, Citius, DGAJ |
| Rendimento (singulares) | Rendimento declarado, encargos, agregado | Open banking, declarações, IRS (com consentimento) |

> Os "pesos" de cada dimensão **não são fixados arbitrariamente no código** — são aprendidos e validados no modelo de scoring ([secção 8](#8-motor-de-scoring-e-model-risk-management)).

---

## 8. Motor de Scoring e Model Risk Management

Esta é a peça que torna o sistema defensável. Substitui os "pesos mágicos" (30/35/15/12/8) do desenho original por um modelo treinado, calibrado e validado.

### 8.1 Modelo

- **Tipo:** modelos interpretáveis por segmento — regressão logística com *scorecard* (WoE/IV) e/ou GBM (XGBoost) com **constraints monotónicas** para garantir sentido de negócio e explicabilidade.
- **Segmentação:** modelos distintos para pessoa singular (consumo), PME e corporate. Não usar um modelo único para naturezas diferentes.
- **Output:** PD a 12 meses **calibrada** (ex.: Platt/isotónica), mapeada para score 0–1000 e *risk class*.
- **Reason codes:** derivados das maiores contribuições negativas do scorecard/SHAP — exigíveis para o direito à explicação.
- **Treino:** Python (scikit-learn/XGBoost) em Azure ML; exportação para **ONNX**; inferência determinística em .NET via ONNX Runtime.

### 8.2 Governança de modelos (Model Risk Management)

| Requisito | Implementação |
|---|---|
| Registo de modelos | Model Registry com versão, dataset, hiperparâmetros, métricas, autor, data, aprovação |
| Validação independente | Equipa/função separada do desenvolvimento valida antes de produção (gate no CI/CD) |
| Métricas mínimas | AUC/Gini, KS, calibração (curva e Brier), estabilidade (PSI), *fairness* por grupos protegidos |
| Backtesting | PD prevista vs. default observado, periódico; relatório arquivado |
| Challenger models | Modelo alternativo em sombra; comparação contínua de performance |
| Drift / PSI | Monitor de *Population Stability Index* em features e score; alerta e reavaliação |
| Documentação | *Model card* por versão (finalidade, dados, limites, métricas, riscos) |
| Reprodutibilidade | Feature snapshot hash + seed + versão guardados em cada decisão |
| Fairness | Testes de disparate impact; mitigação documentada; sem variáveis proibidas (ver 12.4) |

### 8.3 Gate de promoção a produção (CI/CD)

```
Treino → Validação independente → Model card aprovado →
  Métricas ≥ thresholds → Fairness OK → Aprovação formal (CRO/risco) →
    Registo de versão → Deploy shadow → Promoção
```

Nenhum modelo entra em produção sem passar o gate. O pipeline de CI/CD **falha** se faltar model card, validação ou aprovação.

---

## 9. Integrações com Fontes de Dados

### 9.1 Mapa de integrações

| Fonte | Tipo | Prioridade | Auth | Cache | Notas |
|---|---|---|---|---|---|
| **CRC / BdP** | REST regulatória | P0 | OAuth2 + certificado (BPnet) | **Sem cache** | Consulta obrigatória + reporte mensal |
| Orbis BvD (Moody's) | REST | P0 | API Key + IP allowlist | 24h | Dados empresa/UBO |
| SABI / Informa D&B | REST | P0 | OAuth2 | 24h | Demonstrações financeiras |
| World-Check LSEG | REST | P0 | OAuth2 | 1h | Sanções/PEP — alta frescura |
| Yapily (open banking PSD2) | REST | P0 | OAuth2 per-user | 4h | Cash-flow, rendimento (com consentimento) |
| IES via AT | REST/ficheiro | P0 | Certificado | 24h | Informação empresarial simplificada |
| Creditsafe | REST | P1 | API Key | 24h | Fallback empresarial |
| Citius / DGAJ | Scraping estruturado | P1 | Sessão | 12h | Insolvências, penhoras |
| Sustainalytics / MSCI ESG | REST | P2 | API Key | 24h | ESG (empresas relevantes) |

### 9.2 Padrão de adaptador

```csharp
public interface IDataProvider
{
    string ProviderName { get; }
    Segment[] SupportedSegments { get; }
    bool IsRegulatorySource { get; } // se true: cache proibido, log reforçado
    Task<ProviderResponse> FetchAsync(string entityId, ProviderOptions opt, CancellationToken ct);
    Task<bool> HealthCheckAsync(CancellationToken ct);
}
```

- **Resiliência:** Polly (retry exponencial, circuit breaker, timeout) por provider.
- **Fallback:** se uma fonte falha, a feature correspondente é marcada como ausente e a qualidade de dados desce; o motor de scoring trata ausências de forma definida (não inventa). Se for fonte **regulatória obrigatória** (CRC), o pipeline escala para revisão e não decide automaticamente.
- **DPA:** contrato de subprocessamento com cada fornecedor; registo no RoPA (Art. 30 RGPD).

---

## 10. Integrações Regulatórias (BdP, UIF, CRC)

| Integração | Finalidade | Canal | Frequência |
|---|---|---|---|
| **CRC — consulta** | Responsabilidades de crédito do titular | BPnet / API com certificado | Por pedido (sem cache) |
| **CRC — reporte** | Comunicação de responsabilidades assumidas | BPnet (ficheiro/serviço) | Mensal |
| **UIF — goAML** | Comunicação de operações suspeitas | Portal/ficheiro goAML | Quando aplicável |
| **RPB / BPnet** | Reportes prudenciais e de informação | BPnet | Conforme calendário |
| **DigitalSign** | Assinatura qualificada de documentos/decisões | API DigitalSign | Por documento |

> A integração CRC tem dupla natureza (consulta + reporte). Modelar `ICrcGateway` com `QueryAsync` e `SubmitMonthlyReportAsync` separados, ambos com certificado em Key Vault e logging reforçado.

---

## 11. Modelo de Dados

Núcleo em **event sourcing** (append-only) + read models. Tabelas essenciais:

```sql
-- Pedido
CREATE TABLE credit_requests (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id       UUID NOT NULL,
    applicant_type  VARCHAR(10) NOT NULL,        -- NATURAL | LEGAL
    subject_ref     VARCHAR(64) NOT NULL,        -- pseudonimizado (token), não NIF em claro
    segment         VARCHAR(10) NOT NULL,        -- CONSUMER | SME | CORPORATE
    amount_requested DECIMAL(15,2) NOT NULL,
    currency        VARCHAR(3) DEFAULT 'EUR',
    term_months     INTEGER,
    purpose         TEXT,
    status          VARCHAR(30) NOT NULL,
    consent_id      UUID NOT NULL,               -- liga ao registo de consentimento RGPD
    created_by      UUID NOT NULL,
    created_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Score (produzido pelo motor validado; NUNCA por LLM)
CREATE TABLE credit_scores (
    id                 UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    request_id         UUID NOT NULL REFERENCES credit_requests(id),
    score_points       INTEGER NOT NULL CHECK (score_points BETWEEN 0 AND 1000),
    pd_12m             DECIMAL(6,5) NOT NULL,
    risk_class         VARCHAR(20) NOT NULL,
    reason_codes       JSONB NOT NULL,           -- [{code, description, weight}]
    shap_values        JSONB NOT NULL,           -- contribuições do MODELO
    model_version      VARCHAR(40) NOT NULL,
    feature_snapshot_hash VARCHAR(64) NOT NULL,  -- reprodutibilidade
    challenger_version VARCHAR(40),
    challenger_pd_12m  DECIMAL(6,5),
    created_at         TIMESTAMPTZ DEFAULT NOW()
);

-- Avaliação de solvabilidade (DL 133/2009)
CREATE TABLE solvency_assessments (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    request_id      UUID NOT NULL REFERENCES credit_requests(id),
    income_verified DECIMAL(15,2),
    total_charges   DECIMAL(15,2),
    dsti            DECIMAL(5,4),                -- debt service to income
    lti             DECIMAL(6,3),                -- loan to income
    stress_rate_bps INTEGER,                     -- choque de taxa aplicado
    stress_pass     BOOLEAN,
    method_notes    TEXT,
    created_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Proposta (regras + modelo; sem LLM)
CREATE TABLE credit_proposals (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    score_id        UUID NOT NULL REFERENCES credit_scores(id),
    limit_suggested DECIMAL(15,2),
    term_months     INTEGER,
    rate_spread_bps INTEGER,
    guarantees      JSONB,
    covenants       JSONB,
    narrative_dossier TEXT,                      -- texto LLM, grounding-checked
    narrative_grounded BOOLEAN NOT NULL DEFAULT FALSE,
    llm_model_version VARCHAR(60),               -- tag Ollama do modelo local (reprodutibilidade)
    generated_at    TIMESTAMPTZ DEFAULT NOW()
);

-- Decisão humana (meaningful review)
CREATE TABLE credit_decisions (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    request_id      UUID NOT NULL REFERENCES credit_requests(id),
    proposal_id     UUID NOT NULL REFERENCES credit_proposals(id),
    decided_by      UUID NOT NULL,
    decision        VARCHAR(20) NOT NULL,        -- APPROVED | CONDITIONAL | REFUSED
    justification   TEXT,                        -- obrigatório se diverge ou se adverso
    ai_recommendation VARCHAR(20),
    override_flag   BOOLEAN NOT NULL,
    review_duration_ms INTEGER,                  -- prova de revisão não-trivial
    model_version   VARCHAR(40) NOT NULL,
    decided_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Explicação ao titular (Art. 22 RGPD)
CREATE TABLE applicant_explanations (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    decision_id     UUID NOT NULL REFERENCES credit_decisions(id),
    main_factors    JSONB NOT NULL,              -- reason codes em linguagem clara
    right_to_contest TEXT,
    delivered_at    TIMESTAMPTZ,
    created_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Caso AML
CREATE TABLE aml_cases (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    request_id      UUID REFERENCES credit_requests(id),
    risk_rating     VARCHAR(20) NOT NULL,        -- LOW | MEDIUM | HIGH
    sanctions_hit   BOOLEAN NOT NULL,
    pep_flag        BOOLEAN NOT NULL,
    screening_refs  JSONB,
    uif_reported    BOOLEAN DEFAULT FALSE,
    uif_report_ref  VARCHAR(64),
    created_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Registo de modelos (MRM)
CREATE TABLE model_registry (
    version         VARCHAR(40) PRIMARY KEY,
    segment         VARCHAR(10) NOT NULL,
    algorithm       VARCHAR(40) NOT NULL,
    training_dataset_ref VARCHAR(128) NOT NULL,
    metrics         JSONB NOT NULL,              -- auc, gini, ks, brier, psi, fairness
    model_card_uri  TEXT NOT NULL,
    validated_by    UUID,
    validated_at    TIMESTAMPTZ,
    approved_by     UUID,
    approved_at     TIMESTAMPTZ,
    status          VARCHAR(20) NOT NULL,        -- DRAFT|VALIDATED|APPROVED|SHADOW|PROD|RETIRED
    created_at      TIMESTAMPTZ DEFAULT NOW()
);

-- Auditoria imutável (event store / append-only)
CREATE TABLE audit_log (
    id          BIGSERIAL PRIMARY KEY,
    event_at    TIMESTAMPTZ DEFAULT NOW(),
    tenant_id   UUID,
    user_id     UUID,
    event_type  VARCHAR(60) NOT NULL,
    entity_type VARCHAR(50),
    entity_id   UUID,
    payload     JSONB,
    prev_hash   VARCHAR(64),                     -- encadeamento para integridade
    row_hash    VARCHAR(64)
);
-- Sem UPDATE/DELETE: aplicar trigger/permissões que bloqueiam mutação.
```

> **Privacidade no modelo de dados:** `subject_ref` é um token pseudonimizado; o NIF/identificação em claro vive numa tabela separada com encriptação a nível de coluna e acesso restrito, ligada por chave protegida (separação de identificadores).

---

## 12. Conformidade — RGPD e Art. 22

Como o sistema avalia **pessoas singulares**, o Art. 22 (decisões individuais automatizadas) aplica-se diretamente.

### 12.1 Base legal

- **Crédito ao consumo / contrato:** Art. 6(1)(b) — diligências pré-contratuais a pedido do titular.
- **Obrigações legais** (avaliação de solvabilidade, AML, CRC): Art. 6(1)(c).
- **Interesse legítimo** (Art. 6(1)(f)) apenas como base subsidiária e documentada para componentes específicos, com teste de ponderação (LIA).
- Evitar depender de "interesse legítimo" como base única para a decisão de crédito — frágil.

### 12.2 Art. 22 — decisão automatizada

- O sistema **propõe**; a decisão final é de um humano com **revisão significativa** (vê dossier, pode divergir, justifica; `review_duration_ms` e `override_flag` provam que não é carimbo).
- Em caso de decisão potencialmente adversa a pessoa singular, garantir explicitamente intervenção humana.
- **Direito à explicação:** `applicant_explanations` entrega os fatores principais em linguagem clara (a partir dos reason codes), com direito a contestar e a obter revisão humana.

### 12.3 Direitos e governance de dados

- **Minimização:** só features necessárias e justificadas no model card.
- **Retenção:** dados de decisão conservados pelo período legal (obrigações contabilísticas/prudenciais); dados pessoais não necessários são pseudonimizados/eliminados conforme política documentada.
- **RoPA (Art. 30):** registo de todas as atividades de tratamento e subprocessadores.
- **DPIA (Art. 35):** obrigatória — scoring de pessoas singulares em larga escala é tratamento de alto risco. Produzir e manter atualizada.
- **DPA com providers:** contratos de subprocessamento com todos (Orbis, D&B, World-Check, Yapily, etc.).
- **Residência:** dados na UE (West Europe). **A IA generativa corre on-premise (Ollama), pelo que não há subprocessador de IA externo nem transferência de dados pessoais para modelos em cloud** — o que elimina uma categoria inteira de risco RGPD e simplifica o RoPA e a DPIA.

### 12.4 Variáveis proibidas e fairness

- **Nunca** usar como feature: origem racial/étnica, convicções religiosas/políticas, saúde, orientação sexual, filiação sindical (Art. 9 RGPD) — nem *proxies* óbvios.
- Testar *disparate impact* por grupos protegidos; documentar mitigações no model card.
- Decisões não podem assentar em categorias especiais nem em proxies não justificados.

---

## 13. Conformidade — EU AI Act (alto risco)

Scoring de crédito de pessoas singulares = **Anexo III §5(b)** → alto risco. A instituição é *provider* (desenvolve) e *deployer* (usa). Obrigações principais a implementar como funcionalidades do produto:

| Art. | Obrigação | Implementação no sistema |
|---|---|---|
| 9 | Sistema de gestão de risco | Processo documentado e contínuo de risco do modelo (liga ao MRM) |
| 10 | Governança de dados | Feature Store versionada, qualidade, representatividade, sem leakage |
| 11 | Documentação técnica | Model cards + documentação de arquitetura por versão |
| 12 | Registo de eventos (*logging*) | Event store append-only com encadeamento de hash |
| 13 | Transparência ao deployer/utilizador | Reason codes, limites do modelo, instruções de uso |
| 14 | Supervisão humana | Human-in-the-loop com revisão significativa e poder de override |
| 15 | Exatidão, robustez, cibersegurança | Métricas mínimas, testes de robustez, monitor de drift |
| 26 | Obrigações do deployer | Uso conforme instruções, monitorização, registo de operação |
| (registo UE) | Registo do sistema | Inscrição na base de dados da UE quando exigível, conforme papel |

> **Datas:** planear para **2 de agosto de 2026**; acompanhar o *Digital Omnibus* (proposta de diferimento para **2 de dezembro de 2027**), ainda não publicado em Jornal Oficial à data deste blueprint.

---

## 14. Conformidade — AML/CFT e Solvabilidade

### 14.1 AML/CFT (Lei n.º 83/2017)

- **Identificação e diligência** do cliente antes da concessão (CDD; EDD para risco elevado/PEP).
- **Triagem** contra listas de sanções (UE, ONU, OFAC, HMT) e PEP — bloqueante em caso de match positivo de sanções.
- **Risk rating** do cliente (LOW/MEDIUM/HIGH) com fatores documentados.
- **Comunicação à UIF** via goAML quando exista suspeita; `aml_cases` regista referência e estado.
- **Conservação** de registos pelo período legal.

### 14.2 Avaliação de solvabilidade (DL n.º 133/2009 / CCD)

- Obrigatória no crédito ao consumo, com base em informação suficiente e verificada.
- Calcular **DSTI** e **LTI**, aplicar **teste de esforço** (choque de taxa) e registar método.
- Concessão não pode assentar apenas no valor da garantia — tem de assentar na capacidade de reembolso.
- Resultado integra o pacote de decisão e a explicação ao titular.

### 14.3 Monitorização pós-concessão (EBA GL secção 8)

- *Early warning indicators* (atrasos, deterioração de rácios, sinais de open banking).
- *Watchlist* e processo de escalonamento documentado.

---

## 15. Segurança

### 15.1 AuthN/Z

```
RBAC por unidade:
ROLE_ANALYST        → submete pedidos, vê dossiers, decide (MFA obrigatório)
ROLE_RISK_VALIDATOR → valida e aprova modelos (segregação face a quem desenvolve)
ROLE_AML_OFFICER    → gere casos AML, comunica à UIF
ROLE_AUDITOR        → leitura do registo de auditoria
ROLE_ADMIN          → gestão de unidades/utilizadores (equipa interna)
```

- Entra ID (MSAL), MFA, JWT 1h + refresh, RLS por `tenant_id` no PostgreSQL.
- **Segregação de funções:** quem desenvolve o modelo não o valida nem o aprova.

### 15.2 Encriptação

| Dado | Em repouso | Em trânsito |
|---|---|---|
| Dados de análise | AES-256 (TDE) | TLS 1.3 |
| Identificadores pessoais (NIF, etc.) | Encriptação a nível de coluna + tabela separada | TLS 1.3 |
| Dossiers (Blob) | AES-256 (SSE) | TLS 1.3 |
| Segredos/certificados | Azure Key Vault | TLS 1.3 |

- Alinhamento com **DORA** (resiliência operacional digital) para gestão de risco de TIC e de terceiros.

---

## 16. Observabilidade, Auditoria e Drift

- **Auditoria imutável:** event store append-only com encadeamento de hash (`prev_hash`/`row_hash`); sem UPDATE/DELETE.
- **Reprodutibilidade:** cada decisão guarda versão de modelo, feature snapshot hash e seed.
- **Drift:** monitor de PSI em features e score; alerta e gatilho de reavaliação de modelo.
- **Challenger:** comparação contínua principal vs. sombra.
- **Métricas operacionais:** latência, taxa de erro de providers, indisponibilidade de fonte regulatória (alerta imediato).
- **Exportações para supervisor:** relatórios de decisões, validação e drift exportáveis em formato legível.

---

## 17. Diferenciadores Competitivos

O que torna o produto competitivo sem comprometer a conformidade:

1. **Explicabilidade de nível regulatório como feature de venda** — reason codes + SHAP + explicação ao titular prontos para auditoria e para o cliente final.
2. **Compliance-as-code** — gates de CI/CD que bloqueiam deploy sem model card, validação e fairness; conformidade demonstrável, não documental.
3. **Time-to-decision** — pipeline paralelo na recolha, determinístico no scoring; decisões em minutos com dossier completo.
4. **Multi-segmento** — consumo, PME e corporate com modelos próprios na mesma plataforma.
5. **Challenger contínuo** — melhoria de modelo sem risco, com prova de performance para o risco/CRO.
6. **Open banking nativo** — rendimento e cash-flow reais (Yapily/PSD2) elevam a qualidade da solvabilidade.
7. **IA 100% on-premise** — toda a inferência generativa corre localmente (Ollama); nenhum dado de cliente sai do banco, sem subprocessador de IA externo. Argumento forte de privacidade, soberania de dados e DORA, e diferenciador comercial face a soluções dependentes de cloud.
8. **AML integrado** — triagem e caso UIF no mesmo fluxo, sem ferramenta externa.
9. **Cobertura ibérica/europeia** — arquitetura de providers extensível (CIRBE, etc.) por configuração.
10. **Reprodutibilidade total** — qualquer decisão reconstruível, o que reduz risco legal e de litígio.

---

## 18. Plano de Testes

### 18.1 Pirâmide

```
        E2E (~5%)         Playwright — fluxos críticos de decisão
    Integração (~20%)     TestContainers (PostgreSQL, Redis), WireMock (providers)
     Unitários (~75%)     xUnit + Moq — scoring, solvabilidade, regras
```

### 18.2 Testes de arquitetura (impõem a fronteira regulatória)

- [ ] `INarrativeWriter` **não** depende de `IScoringEngine` (teste NetArchTest/ArchUnitNET — falha o build se depender).
- [ ] `Domain`/`Application` não referenciam SDKs de LLM, EF, HTTP ou Azure.
- [ ] Nenhuma implementação de LLM devolve números ausentes do `ScoreResult`.

### 18.3 Testes de scoring e modelo

- [ ] Inferência ONNX determinística (mesmo input → mesmo output).
- [ ] Reason codes consistentes com SHAP.
- [ ] Calibração: PD prevista alinha com observada (backtesting).
- [ ] Tratamento definido de features ausentes (não inventa).
- [ ] Gate de promoção falha sem model card/validação/aprovação.

### 18.4 Testes de conformidade

- [ ] Decisão adversa a pessoa singular força revisão humana e gera explicação.
- [ ] Override exige justificação; `review_duration_ms` registado.
- [ ] CRC nunca servida de cache.
- [ ] Match de sanções bloqueia pipeline e abre caso AML.
- [ ] Auditoria não aceita UPDATE/DELETE; cadeia de hash íntegra.
- [ ] Grounding check rejeita narrativa com número não presente nos inputs.

### 18.5 Carga

| Cenário | Target |
|---|---|
| 10 análises simultâneas | < 90s para 95% |
| 100 req/min à API | P99 < 500ms |
| Provider lento (15s) | Sistema não bloqueia |
| Fonte regulatória offline | Escala para revisão em < 5s |

---

## 19. Faseamento de Entrega

> Solução completa entregue por incrementos; cada fase é produção-conforme, não um protótipo descartável.

| Fase | Conteúdo |
|---|---|
| F1 — Núcleo conforme | Pipeline determinístico, motor de scoring (1 segmento), human review, auditoria imutável, RGPD/Art.22, CRC consulta |
| F2 — Model risk completo | Model Registry, validação independente, backtesting, drift, challenger, gates CI/CD |
| F3 — AML + solvabilidade | Triagem sanções/PEP, casos UIF/goAML, DSTI/LTI/teste de esforço, CRC reporte |
| F4 — Multi-segmento + IA narrativa | Modelos PME/corporate, INarrativeWriter com grounding check, open banking |
| F5 — Competitivo | Monitorização pós-concessão (EWI), exportações supervisor, extensão ibérica (CIRBE), dashboards de risco |

---

## 20. Estrutura do Repositório

```
/credit-ai/
├── src/
│   ├── CreditAI.Domain/              # Entidades, value objects (sem SDKs)
│   ├── CreditAI.Application/         # Use cases, ports, DTOs, validators
│   │   └── Abstractions/             # IScoringEngine, INarrativeWriter (SEPARADOS),
│   │                                 # IModelRegistry, IDataProvider, ICrcGateway,
│   │                                 # IAmlScreening, ISolvencyAssessor
│   ├── CreditAI.Infrastructure/
│   │   ├── Scoring/                  # ONNX Runtime, reason codes (NÃO chama LLM)
│   │   ├── Narrative/                # Ollama adapter (local) + grounding check (NÃO calcula)
│   │   ├── Agents/                   # Recolha/normalização (Semantic Kernel)
│   │   ├── Providers/                # Adaptadores: CRC, Orbis, SABI, World-Check...
│   │   ├── Regulatory/               # CRC/BPnet, UIF goAML, DigitalSign
│   │   ├── ModelRegistry/            # MLflow/registo, model cards
│   │   ├── Persistence/              # EF Core, event store, migrations
│   │   └── Aml/                      # Triagem, risk rating
│   ├── CreditAI.API/                 # Controllers, middleware (audit, idempotency)
│   └── CreditAI.Web/                 # Blazor Server + MudBlazor
├── ml/                               # Python: treino, validação, export ONNX, SHAP
│   ├── training/
│   ├── validation/                   # Scripts de validação independente, fairness
│   └── model_cards/
├── tests/
│   ├── CreditAI.UnitTests/
│   ├── CreditAI.ArchitectureTests/   # NetArchTest: impõe a fronteira LLM/scoring
│   ├── CreditAI.IntegrationTests/    # TestContainers + WireMock
│   └── CreditAI.E2ETests/            # Playwright
├── infra/
│   ├── terraform/
│   └── azure-pipelines.yml           # inclui gate de validação de modelo
├── docs/
│   ├── architecture/                 # ADRs, diagramas
│   ├── compliance/                   # DPIA, RoPA, AI Act docs, model risk policy
│   └── api/
└── .cursorrules
```

---

## 21. Convenções para Cursor AI

Colocar o conteúdo abaixo em `.cursorrules` na raiz. São regras **invioláveis**; o Cursor deve recusar gerar código que as quebre.

```
# .cursorrules — Plataforma de Decisão de Crédito (instituição supervisionada BdP)

## Fronteira regulatória (CRÍTICA — nunca violar)
- O LLM NUNCA calcula score, PD, limite, taxa, prazo ou decisão.
- O LLM só escreve texto a partir de números já fixados (ScoreResult / CreditProposal).
- INarrativeWriter NUNCA depende de IScoringEngine, de providers ou de fontes de dados.
- O motor de scoring (IScoringEngine) é determinístico, validado e versionado (ONNX). Sem aleatoriedade não registada.
- Toda decisão regista: model_version, feature_snapshot_hash, fontes e inputs.

## IA local (sem cloud)
- Toda a inferência LLM é local via Ollama (qwen3:14b ou equivalente). NUNCA chamar APIs de IA em cloud (Anthropic, OpenAI, etc.).
- O adapter de LLM só comunica com o endpoint Ollama interno; sem egress para a internet.
- Grounding check é OBRIGATÓRIO e bloqueante: narrativa só é guardada com narrative_grounded = true.
- Se o LLM falhar/indisponível: entregar dossier sem narrativa (números + reason codes), nunca texto não verificado, nunca bloquear a decisão.
- temperature <= 0.2; modo non-thinking; registar versão/tag do modelo usada.

## Clean Architecture
- Domain e Application não importam EF, HTTP, Azure SDK ou SDK de LLM.
- Dependências apontam para dentro; infraestrutura implementa ports da Application.
- Interfaces antes de implementações.

## Conformidade
- Pessoas singulares: respeitar Art. 22 RGPD (revisão humana significativa + explicação).
- Nunca usar categorias especiais do Art. 9 RGPD nem proxies como features.
- CRC: nunca cachear; consulta por pedido; reporte mensal.
- Match de sanções: bloquear pipeline e abrir caso AML.
- Auditoria: append-only; nunca gerar código que faça UPDATE/DELETE em audit_log.

## Qualidade
- C# 13 / .NET 9. Async com CancellationToken em todo o I/O.
- Testes: unitários + testes de arquitetura (NetArchTest) que impõem a fronteira LLM/scoring.
- Sem segredos em código; usar Key Vault / App Configuration.
- Validação de inputs em todos os endpoints; idempotência em comandos de decisão.

## Idioma
- Mensagens ao utilizador final e dossiers em português (PT-PT).
- Código, identificadores e comentários técnicos em inglês.
```

---

*Blueprint v2.0 — refundação conforme com o quadro regulatório de uma instituição supervisionada pelo Banco de Portugal. Sujeito a parecer jurídico-regulatório formal antes de produção, em especial quanto a Art. 22 RGPD, DPIA, classificação AI Act e deveres AML.*
