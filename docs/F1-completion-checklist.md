# F1 — Núcleo conforme (checklist 100%)

- [x] Pipeline determinístico com auditoria `PIPELINE_*`
- [x] Motor de scoring por segmento + registry
- [x] Human review + override + `ReviewDurationMs`
- [x] Auditoria append-only + cadeia de hash
- [x] Consentimentos RGPD no intake + `CONSENT_RECORDED`
- [x] Art. 22 — escalonamento consumo + gate `FinalizeDecision`
- [x] CRC consulta no pipeline (stub dev; gateway BPnet Production configurável)
- [x] Testes: `F1ComplianceTests`, `CreditProcessCompletionTests`
- [x] Documentação: `docs/compliance/`, ADR-001

**F1 lógica: 100%** (produção CRC real = credenciais BPnet do banco, fora do código).
