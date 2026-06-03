# Política de narrativa IA (F4)

## Fronteira regulatória

- O LLM **não** calcula score, PD, limite, taxa nem decisão.
- `INarrativeWriter` recebe apenas `ScoreResult` e `CreditProposal` já calculados.
- Implementação em `Infrastructure.Narrative`; sem SDK cloud (OpenAI/Anthropic proibidos em testes de arquitetura).

## Grounding

1. Factos serializados em JSON (`NarrativeFactsSerializer`).
2. `NumericNarrativeGroundingChecker` valida tokens numéricos no texto.
3. Se falhar: re-tentativas (`Ollama:MaxGroundingRetries`) e depois narrativa vazia + `NarrativeGrounded = false`.
4. Texto de dossier **só** é guardado em BD quando `NarrativeGrounded = true`.

## Multi-segmento

| Segmento | Modelo produção | Open banking |
|----------|-----------------|--------------|
| Consumer | `consumer-v1.0.0` | Sim |
| SME | `sme-v1.0.0` | Sim |
| Corporate | `corporate-v1.0.0` | Não (stub) |

## Ollama (produção)

Configurar `Ollama:Enabled=true`, `BaseUrl` interno, modelo local (ex. `qwen3:14b`). Ver `appsettings.Production.json`.
