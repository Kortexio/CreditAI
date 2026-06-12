# Integrações de produção — CreditAI

## Modos

Cada integração usa `Integrations:{Nome}:Mode`:

| Mode | Comportamento |
|------|----------------|
| `Stub` | Adaptadores locais (desenvolvimento) |
| `Production` | HTTP real + segredos (Key Vault ou Configuration) |

## CRC / BPnet (Portugal)

- `Integrations:Crc:Mode=Production`
- `Integrations:Crc:BaseUrl` — URL base BPnet
- Certificado cliente mTLS:
  - Key Vault: `Integrations:Bpnet:ClientCertificateSecretName` (PFX base64)
  - Dev: `Integrations:Bpnet:ClientCertificatePath` + password em config/secret
- **Sem cache** (obrigatório regulatório)

## CIRBE / BdE (Espanha — expansão ibérica)

- Activar: `Integrations:IberianExpansion:EnableSpainExpansion=true`
- Pedidos com `ApplicantMarket=Spain` (ou NIF/CIF espanhol) consultam **CIRBE** em vez de CRC
- `Integrations:Cirbe:Mode=Production` + `BaseUrl` (mTLS, mesmo padrão BPnet)
- Exportação mensal CIRBE (F5) mantém-se em `/api/regulatory/cirbe-export`

## Providers (Yapily, Orbis, SABI, IES, Creditsafe, Moody's EDF, ESG)

- `BaseUrl` + credenciais por provider
- **Yapily** — Basic auth (`ApplicationId` = `applicationUuid` do JSON da consola; segredo em `Integrations:Yapily:ApiKey` via user-secrets ou Key Vault). Health check: `GET /institutions`. Sandbox: mesma URL `https://api.yapily.com` + registo do banco `modelo-sandbox` na consola Yapily.
- Demais providers: `ApiKeySecretName` (Bearer)
- Resposta esperada: JSON `Dictionary<string, double>` de métricas
- **Moody's EDF** (`Integrations:MoodysEdf`): `probability_of_default`, `lgd_estimate`, `edf_implied_rating_score` (SME/Corporate)
- **ESG** (`Integrations:Esg`): `esg_risk_score`, `esg_controversy_index`, `climate_risk_score` (SME/Corporate)

## World-Check (AML)

- `Integrations:WorldCheck:Mode=Production`
- POST `FetchPathTemplate` com corpo do pedido de screening

## Citius (Dados judiciais — Portugal)

- **Apenas entrada manual** (portal sem API)
- `Integrations:Citius:Mode=Manual`
- Aplicável a segmentos SME/Corporate (Portugal)
- Campos disponíveis: `insolvency_proceedings_count`, `active_enforcement_count`, `total_debt_amount_eur`, `has_criminal_records`
- Impacto no scoring: processos de insolvência e execuções reduzem `sanctions_screen_score` no agente `SanctionsAml`
- Consulta ao portal Citius (https://citius.mj.pt) deve ser feita manualmente por analistas antes de preencher formulário no CreditAI

## Azure Key Vault

```json
"Integrations": {
  "KeyVault": { "VaultUri": "https://my-kv.vault.azure.net/" }
}
```

A API carrega segredos no startup (`DefaultAzureCredential`). Nomes de segredo referenciados em `ApiKeySecretName` / certificados BPnet.

## Entra ID

```bash
Authentication__Mode=Entra
Authentication__Authority=https://login.microsoftonline.com/{tenant}/v2.0
Authentication__Audience=api://creditai
Authentication__ClientId={web-client-id}
Authentication__ClientSecret={from-keyvault}
Authentication__ApiScope=api://creditai/access_as_user
```

Registar app API (scope `access_as_user`) e app Web (OIDC). Atribuir roles `Analyst`, `Supervisor`, etc.

## RLS PostgreSQL

1. Migration `EnableTenantRowLevelSecurity` (política em `credit_requests`)
2. `Integrations:Tenant:EnablePostgreSqlRls=true`
3. Enviar `X-Tenant-Id` ou claim `tenant_id` / `tid` em cada pedido API

## Ollama (narrativa on-prem)

Produção (`appsettings.Production.json`):

```json
"Ollama": { "Enabled": true, "BaseUrl": "http://192.168.68.67:11434", "Model": "qwen3.5:9b" }
```

Variáveis legadas: `OLLAMA_ENABLED`, `OLLAMA_BASE_URL`, `OLLAMA_MODEL`.

## Arranque local (stubs)

Manter `Integrations:*:Mode=Stub` e `Authentication:Mode=Development` (default).
