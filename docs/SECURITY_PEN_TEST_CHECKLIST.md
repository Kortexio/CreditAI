# Checklist — Pen test homologação CreditAI

> Preencher após teste de penetração interno ou externo. Anexar relatório PDF em `docs/dossier/10-seguranca/`.

## Autenticação e autorização

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 1 | Endpoints API exigem autenticação (exceto `/health`, OpenAPI dev) | ☐ OK ☐ N/A ☐ Falha | |
| 2 | Token inválido rejeitado (401) | ☐ OK ☐ Falha | |
| 3 | RBAC — Analyst não acede funções Admin | ☐ OK ☐ Falha | |
| 4 | MFA Entra em produção | ☐ OK ☐ Pendente | |

## Input e injecção

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 5 | SQL injection — EF parametrizado | ☐ OK ☐ Falha | |
| 6 | XSS — Blazor encoding | ☐ OK ☐ Falha | |
| 7 | Path traversal uploads/exports | ☐ OK ☐ N/A | |

## Dados sensíveis

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 8 | Passwords/secrets fora do repo | ☐ OK ☐ Falha | |
| 9 | Connection strings não expostas em logs | ☐ OK ☐ Falha | |
| 10 | Audit log não permite alteração | ☐ OK ☐ Falha | Teste Postgres |
| 11 | PII minimizada em exports supervisor | ☐ OK ☐ Revisar | |

## Transporte e headers

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 12 | HTTPS enforced | ☐ OK ☐ Falha | |
| 13 | Headers segurança (HSTS, CSP) | ☐ OK ☐ Parcial | |
| 14 | CORS restrito | ☐ OK ☐ N/A | |

## Dependências

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 15 | `dotnet list package --vulnerable` | ☐ OK ☐ Falha | |
| 16 | Imagens Docker base actualizadas | ☐ OK ☐ Pendente | |

## Regulatório

| # | Verificação | Resultado | Notas |
|---|-------------|-----------|-------|
| 17 | OpenAPI/ReDoc só em Development | ☐ OK ☐ Falha | |
| 18 | Bearer `dev` desactivado em produção | ☐ OK ☐ Verificar | |
| 19 | Tenant isolation (RLS/filter) | ☐ OK ☐ Parcial | |

---

**Data teste:** __________ **Executor:** __________ **Metodologia:** __________

**Findings críticos em aberto:** ☐ Nenhum ☐ Sim (listar abaixo)

**Aprovado para homologação:** ☐ Sim ☐ Não **Assinatura CISO:** __________
