# Checklist — CreditAI Staging Penetration Test

> Fill out after internal or external penetration test. Attach PDF report in `docs/dossier/10-security/`.

## Authentication and Authorization

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 1 | API endpoints require authentication (except `/health`, OpenAPI dev) | ☐ OK ☐ N/A ☐ Fail | |
| 2 | Invalid token rejected (401) | ☐ OK ☐ Fail | |
| 3 | RBAC — Analyst cannot access Admin functions | ☐ OK ☐ Fail | |
| 4 | Entra MFA in production | ☐ OK ☐ Pending | |

## Input and Injection

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 5 | SQL injection — EF parameterized | ☐ OK ☐ Fail | |
| 6 | XSS — Blazor encoding | ☐ OK ☐ Fail | |
| 7 | Path traversal uploads/exports | ☐ OK ☐ N/A | |

## Sensitive Data

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 8 | Passwords/secrets outside repo | ☐ OK ☐ Fail | |
| 9 | Connection strings not exposed in logs | ☐ OK ☐ Fail | |
| 10 | Audit log prevents modification | ☐ OK ☐ Fail | Test Postgres |
| 11 | PII minimized in supervisor exports | ☐ OK ☐ Review | |

## Transport and Headers

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 12 | HTTPS enforced | ☐ OK ☐ Fail | |
| 13 | Security headers (HSTS, CSP) | ☐ OK ☐ Partial | |
| 14 | CORS restricted | ☐ OK ☐ N/A | |

## Dependencies

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 15 | `dotnet list package --vulnerable` | ☐ OK ☐ Fail | |
| 16 | Base Docker images updated | ☐ OK ☐ Pending | |

## Regulatory

| # | Verification | Result | Notes |
|---|-------------|--------|-------|
| 17 | OpenAPI/ReDoc only in Development | ☐ OK ☐ Fail | |
| 18 | Bearer `dev` disabled in production | ☐ OK ☐ Verify | |
| 19 | Tenant isolation (RLS/filter) | ☐ OK ☐ Partial | |

---

**Test date:** __________ **Tester:** __________ **Methodology:** __________

**Critical findings open:** ☐ None ☐ Yes (list below)

**Approved for staging:** ☐ Yes ☐ No **CISO signature:** __________
