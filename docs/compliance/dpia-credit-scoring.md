# DPIA — Scoring de crédito assistido (CreditAI)

**Estado:** Rascunho para revisão DPO | **Sistema:** CreditAI (alto risco EU AI Act Anexo III §5(b))

## Finalidade

Avaliação de solvabilidade e risco de crédito com decisão final humana; scoring determinístico; narrativa LLM opcional e grounded.

## Base legal

- Art. 6(1)(b) — contrato / diligências pré-contratuais
- Art. 6(1)(c) — obrigações legais (AML, solvabilidade, CRC)
- Consentimentos registados no intake (`CONSENT_RECORDED`)

## Art. 22

Revisão humana significativa para consumo com decisão adversa ou PD acima do apetite; `ReviewDurationMs` auditado.

## Minimização

Features documentadas no model card; sem categorias Art. 9 RGPD; teste de fairness em `ml/validation/fairness_check.py`.

## Subprocessadores

Providers configuráveis (Yapily, Orbis, etc.); LLM on-premise (Ollama) — sem cloud generativa por defeito em produção.

## Riscos e mitigações

| Risco | Mitigação |
|-------|-----------|
| Decisão automatizada indevida | Gate Art. 22 + fila human review |
| Viés discriminatório | Fairness gate + monitorização |
| Falha de modelo | MRM, challenger, drift PSI |
| Fuga de dados | RLS tenant, auditoria append-only |
