# AI Narrative Policy (F4)

## Regulatory boundary

- The LLM does **not** calculate score, PD, limit, rate, or decision.
- `INarrativeWriter` receives only pre-calculated `ScoreResult` and `CreditProposal`.
- Implementation in `Infrastructure.Narrative`; no cloud SDK (OpenAI/Anthropic forbidden in architecture tests).

## Grounding

1. Facts serialized in JSON (`NarrativeFactsSerializer`).
2. `NumericNarrativeGroundingChecker` validates numeric tokens in text.
3. If validation fails: retries (`Llm:MaxGroundingRetries`) then empty narrative + `NarrativeGrounded = false`.
4. Dossier text is **only** saved to DB when `NarrativeGrounded = true`.

## Multi-segment

| Segment | Production model | Open banking |
|---------|------------------|--------------|
| Consumer | `consumer-v1.0.0` | Yes |
| SME | `sme-v1.0.0` | Yes |
| Corporate | `corporate-v1.0.0` | No (stub) |

## LLM (production — OpenAI-compatible)

Configure `Llm:Enabled=true`, internal `BaseUrl` (host without `/v1`), model `qwen3.5:9b`. Optional ContextMemory gateway. See `appsettings.Production.json` and [LLM_OPENAI_COMPATIBLE.md](../LLM_OPENAI_COMPATIBLE.md).
