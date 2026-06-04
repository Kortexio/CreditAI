# Documentação CreditAI

> Índice mestre — homologação institucional, conformidade F1–F5 e evidências.

## Homologação e operações

| Documento | Descrição |
|-----------|-----------|
| [OPERACOES_E_HOMOLOGACAO.md](OPERACOES_E_HOMOLOGACAO.md) | Deploy, runbooks, testes, dossier (documento unificado) |
| [CHECKLIST_HOMOLOGACAO_CREDITAI.md](CHECKLIST_HOMOLOGACAO_CREDITAI.md) | Checklist regulatório e de execução |
| [E2E_HOMOLOGACAO.md](E2E_HOMOLOGACAO.md) | 12 cenários E2E + tabela de registo assinável |
| [HOMOLOGACAO_RUNBOOK.md](HOMOLOGACAO_RUNBOOK.md) | Passos técnicos (BD, API, testes, CI) |
| [MATRIZ_REQUISITOS_INSTITUCIONAIS.md](MATRIZ_REQUISITOS_INSTITUCIONAIS.md) | Matriz requisito → implementação → evidência |
| [SECURITY_PEN_TEST_CHECKLIST.md](SECURITY_PEN_TEST_CHECKLIST.md) | Checklist pen test homologação |

## Aplicação

| Documento | Descrição |
|-----------|-----------|
| [DOCUMENTACAO_APLICACAO.md](DOCUMENTACAO_APLICACAO.md) | Arquitetura, stack, fluxos, APIs, segurança |
| [CATALOGO_FUNCIONALIDADES.md](CATALOGO_FUNCIONALIDADES.md) | Catálogo de funcionalidades por módulo |
| [integrations.md](integrations.md) | Integrações externas (CRC, World-Check, Yapily, Ollama) |

## Conformidade por fase (F1–F5)

| Fase | Checklist | Política / ADR |
|------|-----------|----------------|
| F1 — Núcleo conforme | [F1-completion-checklist.md](F1-completion-checklist.md) | [ADR-001](architecture/ADR-001-llm-scoring-separation.md) |
| F2 — Model Risk | [F2-completion-checklist.md](F2-completion-checklist.md) | [model-risk-policy.md](compliance/model-risk-policy.md) |
| F3 — AML + solvabilidade | [F3-completion-checklist.md](F3-completion-checklist.md) | [aml-solvency-policy.md](compliance/aml-solvency-policy.md) |
| F4 — Multi-segmento + IA | [F4-completion-checklist.md](F4-completion-checklist.md) | [narrative-ai-policy.md](compliance/narrative-ai-policy.md) |
| F5 — Monitorização competitiva | [F5-completion-checklist.md](F5-completion-checklist.md) | [post-concession-monitoring-policy.md](compliance/post-concession-monitoring-policy.md) |

## RGPD e governação

| Documento | Descrição |
|-----------|-----------|
| [compliance/dpia-credit-scoring.md](compliance/dpia-credit-scoring.md) | DPIA scoring de crédito |
| [compliance/ropa.md](compliance/ropa.md) | Registo de atividades de tratamento |

## Dossier de evidências

Pasta: [dossier/](dossier/README.md)

Gerar evidências automaticamente:

```powershell
.\scripts\generate-homologation-evidence.ps1 -StartApp
.\scripts\run-e2e-ui-homologation.ps1
.\scripts\run-homologation-full.ps1
```

## Documentos Word (`docs/docx/`)

```powershell
cd scripts/generate-docx-docs
npm install
npm run generate
```

## Model cards

Ver `ml/model_cards/` na raiz do repositório. Gate MRM: `dotnet run --project tools/CreditAI.MrmGate`.
