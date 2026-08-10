# F1 — Core Compliant (100% Checklist)

- [x] Deterministic pipeline with `PIPELINE_*` audit
- [x] Scoring engine by segment + registry
- [x] Human review + override + `ReviewDurationMs`
- [x] Append-only audit + hash chain
- [x] GDPR consents at intake + `CONSENT_RECORDED`
- [x] Art. 22 — consumer escalation + `FinalizeDecision` gate
- [x] CRC consultation in pipeline (stub dev; configurable BPnet gateway Production)
- [x] Tests: `F1ComplianceTests`, `CreditProcessCompletionTests`
- [x] Documentation: `docs/compliance/`, ADR-001

**F1 logic: 100%** (production real CRC = bank's BPnet credentials, outside code).
