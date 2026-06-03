# Integrações de produção — CreditAI

## Modos

Cada integração usa `Integrations:{Nome}:Mode`:

| Mode | Comportamento |
|------|----------------|
| `Stub` | Adaptadores locais (desenvolvimento) |
| `Production` | HTTP real + segredos (Key Vault ou Configuration) |

## CRC / BPnet

- `Integrations:Crc:Mode=Production`
- `Integrations:Crc:BaseUrl` — URL base BPnet
- Certificado cliente mTLS:
  - Key Vault: `Integrations:Bpnet:ClientCertificateSecretName` (PFX base64)
  - Dev: `Integrations:Bpnet:ClientCertificatePath` + password em config/secret
- **Sem cache** (obrigatório regulatório)

## Providers (Yapily, Orbis, SABI, IES, Creditsafe)

- `BaseUrl` + `ApiKeySecretName` (Bearer)
- Resposta esperada: JSON `Dictionary<string, double>` de métricas

## World-Check (AML)

- `Integrations:WorldCheck:Mode=Production`
- POST `FetchPathTemplate` com corpo do pedido de screening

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
"Ollama": { "Enabled": true, "BaseUrl": "http://ollama.internal:11434", "Model": "qwen3:14b" }
```

Variáveis legadas: `OLLAMA_ENABLED`, `OLLAMA_BASE_URL`, `OLLAMA_MODEL`.

## Arranque local (stubs)

Manter `Integrations:*:Mode=Stub` e `Authentication:Mode=Development` (default).
