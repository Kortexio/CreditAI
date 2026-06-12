# Telas de Entrada Manual de Dados - CreditAI

## Data: 2026-06-04

## Visão Geral

Este documento descreve as **10 telas específicas de entrada manual de dados** criadas para o CreditAI, cada uma dedicada a uma fonte de dados específica com formulários otimizados, validações contextuais, guias de preenchimento, e checklists.

---

## 📋 Telas Criadas (Total: 10)

### 1. **CRC/CIRBE** - Central de Responsabilidades de Crédito
**Rota:** `/requests/{requestId}/manual-data/crc`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/CrcEntry.razor`

**Finalidade:**  
Entrada manual de dados de crédito da Central de Responsabilidades de Crédito (Portugal - BdP) ou CIRBE (Espanha - Banco de España).

**Campos:**
- ✅ Tem incidentes ativos? (boolean) *obrigatório*
- ✅ Número de contratos ativos (number) *obrigatório*
- ✅ Justificação (text) *obrigatório*

**Features:**
- ℹ️ Card informativo sobre CRC vs CIRBE
- 📋 Checklist de verificação
- 🔗 Links diretos para portais BdP e Banco de España
- ⚠️ Alertas contextuais para incidentes ativos

---

### 2. **World-Check** - Sanções AML
**Rota:** `/requests/{requestId}/manual-data/worldcheck`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/WorldCheckEntry.razor`

**Finalidade:**  
Screening de sanções AML/PEP obrigatório por lei (Diretiva UE 2015/849).

**Campos:**
- ✅ Match em listas de sanções? (boolean) *obrigatório*
- ✅ Pessoa Politicamente Exposta (PEP)? (boolean) *obrigatório*
- ✅ Justificação e evidências (text) *obrigatório*

**Features:**
- 🚨 Alerta CRÍTICO para matches (obriga investigação)
- 📋 Checklist AML completo
- 🔗 Links para listas OFAC, UN, EU
- ⚠️ Workflow de Due Diligence Reforçada para PEPs

---

### 3. **Citius** - Dados Judiciais Portugal
**Rota:** `/requests/{requestId}/manual-data/citius`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/CitiusEntry.razor`

**Finalidade:**  
Consulta manual ao portal Citius (dados judiciais portugueses) - **SEM API disponível**.

**Campos:**
- ✅ Processos de insolvência ativos (number) *obrigatório*
- ✅ Processos de execução ativos (number) *obrigatório*
- ❌ Montante total em dívida EUR (number) *opcional*
- ❌ Registos criminais (boolean) *opcional*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- ⚖️ Guia de interpretação (0 processos = ✅, 3+ = 🚨)
- 📋 Checklist de consulta
- 🔗 Link direto para portal Citius
- ⚠️ Aviso RGPD sobre consulta de registos criminais

---

### 4. **Yapily** - Open Banking
**Rota:** `/requests/{requestId}/manual-data/yapily`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/YapilyEntry.razor`

**Finalidade:**  
Entrada manual de dados bancários (Open Banking PSD2) quando API Yapily falha.

**Campos:**
- ✅ Rendimento líquido mensal EUR (number) *obrigatório*
- ✅ Índice de estabilidade do rendimento 0-1 (number) *obrigatório*
- ❌ Saldo médio dos últimos 90 dias EUR (number) *opcional*
- ✅ Justificação e fonte dos dados (text) *obrigatório*

**Features:**
- 🏦 Explicação de Open Banking (PSD2)
- ✅ Guia de cálculo do índice de estabilidade (1.0 = fixo, 0.5 = variável)
- 📋 Checklist de consentimento e extratos
- ⚠️ Requisito de consentimento RGPD explícito

---

### 5. **Moody's EDF** - Probabilidade de Default
**Rota:** `/requests/{requestId}/manual-data/moodys`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/MoodysEntry.razor`

**Finalidade:**  
Expected Default Frequency (EDF™) - probabilidade quantitativa de default a 1 ano.

**Campos:**
- ✅ Probabilidade de Default - EDF™ 0-1 (number) *obrigatório*
- ✅ Loss Given Default - LGD 0-1 (number) *obrigatório*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- 📊 Cálculo automático de Expected Loss (EL = PD × LGD)
- 🎨 Indicadores visuais de risco (🟢 <1%, 🔴 >10%)
- 💡 Guia de interpretação EDF (Aaa-C)
- 📋 LGD típica por tipo de dívida (Senior Secured: 30-40%)

---

### 6. **ESG Ratings** - Sustentabilidade
**Rota:** `/requests/{requestId}/manual-data/esg`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/EsgEntry.razor`

**Finalidade:**  
Ratings ambientais, sociais e de governança (ESG) para avaliação de riscos não-financeiros.

**Campos:**
- ✅ Score de risco ESG 0-1 (number) *obrigatório*
- ❌ Risco climático 0-1 (number) *opcional*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- 🌱 Explicação dos pilares E/S/G
- 📊 Interpretação de scores (0-0.10 = Negligible, >0.40 = Severe)
- ⚠️ Lista de setores de alto risco ESG
- 🔗 Links para Sustainalytics, MSCI, S&P Global

---

### 7. **SABI** - Análise Financeira Ibérica
**Rota:** `/requests/{requestId}/manual-data/sabi`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/SabiEntry.razor`

**Finalidade:**  
Rácios financeiros de empresas ibéricas (Bureau van Dijk).

**Campos:**
- ✅ Rácio de Património Líquido (number) *obrigatório*
- ✅ Rácio Corrente (number) *obrigatório*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- 📐 Fórmulas dos rácios (PL/Ativo Total, AC/PC)
- 🎨 Interpretação automática (🟢 >50%, 🔴 <15%)
- 📊 Guia de liquidez (Current Ratio ≥2.0 = boa)
- 📋 Checklist de demonstrações financeiras

---

### 8. **Orbis** - Dados Financeiros Globais
**Rota:** `/requests/{requestId}/manual-data/orbis`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/OrbisEntry.razor`

**Finalidade:**  
Dados financeiros globais de +400M empresas (Bureau van Dijk).

**Campos:**
- ✅ Volume de Negócios (Milhões EUR) *obrigatório*
- ✅ Margem EBITDA 0-1 (number) *obrigatório*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- 💡 Explicação de EBITDA
- 📊 Margens EBITDA típicas por setor (Tecnologia: 20-40%, Supermercados: 2-5%)
- 🎨 Interpretação automática de margem (🟢 ≥30%, 🔴 negativa)
- 🔢 Fórmula de cálculo EBITDA

---

### 9. **IES** - Informação Empresarial Simplificada
**Rota:** `/requests/{requestId}/manual-data/ies`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/IesEntry.razor`

**Finalidade:**  
Índice de crescimento de receita normalizado por setor (Portugal - AT/INE/BPSTAT).

**Campos:**
- ✅ Índice de Receita IES (number) *obrigatório*
- ✅ Justificação e cálculo (text) *obrigatório*

**Features:**
- 🔢 Fórmula de cálculo CAGR
- 📊 Interpretação do índice (1.0 = em linha com setor, >1.2 = forte)
- 💡 Passo-a-passo do cálculo do índice
- 🔗 Links para Portal das Finanças, INE, BPstat

---

### 10. **Creditsafe** - Rating de Crédito Comercial
**Rota:** `/requests/{requestId}/manual-data/creditsafe`  
**Ficheiro:** `src/CreditAI.Web/Pages/ManualData/CreditsafeEntry.razor`

**Finalidade:**  
Rating de crédito comercial e limite de crédito sugerido (maior fornecedor europeu).

**Campos:**
- ✅ Limite de Crédito Sugerido (milhares EUR) *obrigatório*
- ✅ Justificação e fonte (text) *obrigatório*

**Features:**
- ⭐ Interpretação de Rating Bands (A-E)
- 📊 Explicação do Credit Score (0-100)
- 💡 Guia de uso do limite para crédito bancário
- 🎨 Indicadores visuais de limite (🟢 ≥€1M, 🔴 <€25k)

---

## 🎨 Features Comuns a Todas as Telas

### 1. **Layout Responsivo (2 colunas)**
- **Coluna Esquerda (8/12):** Formulário principal
- **Coluna Direita (4/12):** Sidebar com:
  - 📋 Checklist de verificação
  - 💡 Guias de interpretação
  - 📊 Referências e benchmarks
  - 🔗 Links úteis

### 2. **Validações em Tempo Real**
- Campos obrigatórios marcados com `*`
- Validação de intervalos (ex: 0-1 para percentagens)
- Mensagens de erro contextuais
- Bloqueio de submissão se inválido

### 3. **Feedback Visual**
- ✅ **Alertas de sucesso:** Verde (dados guardados)
- ⚠️ **Alertas de aviso:** Amarelo (atenção especial)
- 🚨 **Alertas de erro:** Vermelho (bloqueadores)
- 🎨 **Indicadores dinâmicos:** Cores mudam baseadas em valores

### 4. **Help Text Contextual**
- Tooltips nos campos
- Exemplos de preenchimento
- Placeholders detalhados
- Fórmulas e cálculos explicados

### 5. **Navegação**
- Botão "← Voltar" para página principal
- Redirecionamento automático após submissão (2s)
- Links para páginas relacionadas

### 6. **Auditoria**
- Campo de justificação obrigatório
- Timestamp automático (backend)
- Registo de analista (backend)
- Referência a documentos anexos

---

## 🔄 Integração com Página Principal

A página principal de entrada manual (`ManualDataEntry.razor`) foi atualizada para incluir:

### **Card de Acesso Rápido**
```
🎯 Formulários Específicos por Fonte de Dados
Use os formulários dedicados para melhor experiência e guias contextuais:

[🏦 CRC] [⚠️ World-Check] [💳 Yapily] [⚖️ Citius] ...
```

- Exibe apenas formulários para fontes que falharam/estão pendentes
- Botões coloridos com ícones distintivos
- Um clique leva para formulário específico

### **Formulário Genérico (Fallback)**
Mantido para compatibilidade com fontes sem tela específica ou para preenchimento rápido de múltiplas fontes.

---

## 📊 Mapeamento Fontes → Telas

| Fonte de Dados | Route | Ícone | Cor | Segmentos |
|----------------|-------|-------|-----|-----------|
| CRC/CIRBE | `/crc` | 🏦 | Azul | Consumer, SME, Corporate |
| World-Check | `/worldcheck` | ⚠️ | Vermelho | Todos |
| Yapily | `/yapily` | 💳 | Verde | Consumer, SME |
| Citius | `/citius` | ⚖️ | Cinza | SME, Corporate |
| Moody's EDF | `/moodys` | 📊 | Preto | SME, Corporate |
| ESG Ratings | `/esg` | 🌱 | Verde | SME, Corporate |
| SABI | `/sabi` | 📈 | Azul | SME, Corporate |
| Orbis | `/orbis` | 🌍 | Ciano | SME, Corporate |
| IES | `/ies` | 📋 | Cinza | SME, Corporate |
| Creditsafe | `/creditsafe` | ⭐ | Amarelo | SME, Corporate |

---

## ✅ Checklist de Implementação

- ✅ 10 telas específicas criadas
- ✅ Validações implementadas
- ✅ Help text contextual
- ✅ Checklists de verificação
- ✅ Links úteis para fontes externas
- ✅ Interpretação visual de valores
- ✅ Integração com API backend
- ✅ Navegação entre telas
- ✅ Redirecionamento após submissão
- ✅ Card de acesso rápido na página principal
- ✅ Sem erros de linter
- ✅ Layout responsivo (desktop/tablet)

---

## 🚀 Melhorias Futuras (Opcional)

1. **Upload de Documentos por Tela:**
   - Integrar botão de OCR em cada tela específica
   - Pre-selecionar fonte de dados automaticamente

2. **Histórico por Fonte:**
   - Mostrar últimas entradas manuais para essa fonte
   - Comparar valores atuais com históricos

3. **Validações Cruzadas:**
   - Alertas se valores são inconsistentes entre fontes
   - Ex: EDF muito alto mas Creditsafe com limite alto

4. **Templates de Justificação:**
   - Botões para inserir templates pré-definidos
   - Ex: "Portal indisponível - dados de cliente"

5. **Campos Calculados:**
   - Auto-cálculo de rácios se o utilizador inserir valores absolutos
   - Ex: inserir PL e Ativo Total → calcula Net Worth Ratio

---

## 📝 Documentação do Utilizador

### **Para Analistas:**

**Como usar as telas específicas:**

1. Aceda ao pedido de crédito pendente
2. Clique em "Dados manuais"
3. Se houver fontes pendentes, verá botões coloridos no topo
4. Clique no botão da fonte que deseja preencher
5. Preencha o formulário seguindo as instruções e checklist
6. Adicione justificação detalhada
7. Submeta os dados
8. Sistema redireciona de volta automaticamente

**Dica:** Use os formulários específicos sempre que possível - eles têm guias, exemplos, e validações mais rigorosas!

---

## 🔧 Notas Técnicas

### **Arquitetura:**
- Cada tela é uma página Blazor Server independente
- Reutiliza `CreditAiApiClient` para submissão
- Segue o mesmo fluxo de auditoria da entrada manual genérica
- Validações client-side + server-side

### **Ficheiros:**
```
src/CreditAI.Web/Pages/ManualData/
├── CrcEntry.razor           (CRC/CIRBE)
├── WorldCheckEntry.razor    (World-Check AML)
├── CitiusEntry.razor        (Citius)
├── YapilyEntry.razor        (Open Banking)
├── MoodysEntry.razor        (Moody's EDF)
├── EsgEntry.razor           (ESG Ratings)
├── SabiEntry.razor          (SABI)
├── OrbisEntry.razor         (Orbis)
├── IesEntry.razor           (IES)
└── CreditsafeEntry.razor    (Creditsafe)
```

### **API Endpoint Usado:**
Todas as telas submetem para:
```
POST /api/manual-data/{requestId}
{
  "sourceKey": "...",
  "fields": { ... },
  "justification": "...",
  "submittedBy": "analyst@..."
}
```

---

## 📈 Impacto

### **Antes:**
- ❌ Formulário genérico único
- ❌ Sem guias contextuais
- ❌ Validações básicas
- ❌ Sem checklists
- ❌ Campos confusos para analistas

### **Depois:**
- ✅ 10 telas específicas dedicadas
- ✅ Guias contextuais em cada tela
- ✅ Validações rigorosas e específicas
- ✅ Checklists de verificação
- ✅ Help text e exemplos detalhados
- ✅ Interpretação visual de valores
- ✅ Links diretos para fontes externas
- ✅ UX otimizada por tipo de dado

**Resultado:** Redução de erros de entrada manual, maior velocidade de preenchimento, e conformidade auditável.
