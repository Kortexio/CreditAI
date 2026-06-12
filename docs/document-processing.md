# Processamento de Documentos (OCR + IA)

## Visão Geral

O CreditAI possui um sistema integrado de **OCR (Optical Character Recognition)** e **parsing inteligente de documentos** que permite aos analistas fazer upload de documentos em PDF ou imagem e extrair automaticamente dados estruturados para preencher formulários de entrada manual.

## Arquitetura

### Componentes

1. **DocumentsController** (`/api/documents`)
   - Endpoints REST para upload e processamento de documentos
   - Validação de formato e tamanho de ficheiro

2. **TesseractOcrService** (`IDocumentOcrService`)
   - Extração de texto de PDFs e imagens usando Tesseract OCR
   - Suporte para múltiplos formatos: PDF, PNG, JPG, JPEG, TIFF, BMP
   - Pré-processamento de imagem para melhor precisão

3. **OllamaDocumentParsingService** (`IDocumentParsingService`)
   - Parsing inteligente usando Ollama (LLM local)
   - Extração estruturada de campos baseada em definições do `ManualDataEntryPolicy`
   - 100% on-premise (conformidade regulatória)

### Fluxo de Processamento

```
Upload do Documento (PDF/Imagem)
        ↓
[TesseractOcrService]
  - Extração de texto (OCR)
  - Pré-processamento de imagem
        ↓
    Texto bruto
        ↓
[OllamaDocumentParsingService]
  - LLM local analisa o texto
  - Identifica campos relevantes
  - Extrai valores estruturados
        ↓
Campos estruturados (JSON)
        ↓
Integração com entrada manual
```

## Interface de Utilizador (UI)

### Página de Upload de Documentos

**Caminho:** `/requests/{requestId}/upload-document`

**Funcionalidades:**

1. **Seleção de fonte de dados**
   - BDP CRC (Central de Responsabilidades de Crédito)
   - Citius (Dados judiciais Portugal)
   - World-Check (Sanções AML)
   - Moody's EDF (Risco de default)
   - ESG Ratings (Ratings ambientais/sociais)

2. **Upload de documento**
   - Formatos suportados: PDF, JPG, PNG, TIFF
   - Tamanho máximo: 10MB
   - Progresso em tempo real (OCR → Parsing → Revisão)

3. **Revisão de dados extraídos**
   - Visualização do texto extraído (OCR)
   - Edição de campos extraídos pela IA
   - Justificação obrigatória
   - Submissão para entrada manual

4. **Integração com Manual Data Entry**
   - Botão de acesso direto na página de dados manuais
   - Link no menu de navegação principal

### Acesso

- **Via Menu:** Operações → Upload documentos
- **Via Dados Manuais:** Botão "Upload documento (OCR + IA)" na página de entrada manual

## API Endpoints

### POST /api/documents/{requestId:guid}/process

Processa um documento completo (OCR + Parsing).

**Request:**
- `requestId`: GUID do pedido de crédito
- `file`: Ficheiro (PDF ou imagem)
- `sourceKey`: Fonte de dados (e.g., "CRC", "Citius", "WorldCheck")
- `segment`: Segmento do aplicante (e.g., "Sme", "Corporate", "Consumer")

**Response:**
```json
{
  "success": true,
  "sourceKey": "Citius",
  "extractedText": "Portal CITIUS - Consulta de Processos...",
  "extractedFields": {
    "insolvency_proceedings_count": "0",
    "active_enforcement_count": "1",
    "total_debt_amount_eur": "15000",
    "has_criminal_records": "false"
  },
  "errorMessage": null,
  "ocrConfidence": 0.95,
  "parsingConfidence": 1.0
}
```

**Exemplo cURL:**
```bash
curl -X POST "https://api.creditai.pt/api/documents/12345678-1234-1234-1234-123456789012/process" \
  -H "Authorization: Bearer <token>" \
  -F "file=@citius_consulta.pdf" \
  -F "sourceKey=Citius" \
  -F "segment=Sme"
```

### POST /api/documents/extract-text

Extrai apenas o texto do documento (OCR sem parsing).

**Request:**
- `file`: Ficheiro (PDF ou imagem)

**Response:**
```json
{
  "success": true,
  "extractedText": "Central de Responsabilidades de Crédito\nData: 04/06/2026...",
  "errorMessage": null,
  "confidence": 0.92
}
```

## Formatos Suportados

| Formato | Extensão | Notas |
|---------|----------|-------|
| PDF | `.pdf` | Recomendado para documentos oficiais |
| PNG | `.png` | Boa qualidade para screenshots |
| JPEG | `.jpg`, `.jpeg` | Comprimido, pode reduzir precisão OCR |
| TIFF | `.tiff`, `.tif` | Alta qualidade, ideal para scans |
| BMP | `.bmp` | Sem compressão, grande tamanho |

**Limites:**
- Tamanho máximo: 10 MB por ficheiro
- Resolução recomendada: mínimo 300 DPI para melhor OCR

## Fontes de Dados Suportadas

O sistema pode extrair campos de qualquer fonte configurada no `ManualDataEntryPolicy`:

### CRC / CIRBE (Regulatório)
- `has_active_incidents`: Incidentes ativos
- `active_contracts`: Contratos ativos

### Citius (Judicial)
- `insolvency_proceedings_count`: Processos de insolvência
- `active_enforcement_count`: Execuções ativas
- `total_debt_amount_eur`: Montante total em dívida
- `has_criminal_records`: Registos criminais

### World-Check (AML)
- `sanctions_hit`: Match em listas de sanções
- `pep_flag`: Pessoa politicamente exposta

### Yapily (Open Banking)
- `monthly_net_income`: Rendimento líquido mensal
- `income_stability_index`: Índice de estabilidade
- `avg_balance_90d`: Saldo médio 90 dias

### Orbis / SABI (Financeiro)
- `turnover_meur`: Volume de negócios
- `ebitda_margin`: Margem EBITDA
- `net_worth_ratio`: Rácio património líquido
- `current_ratio`: Rácio corrente

### Moody's EDF
- `probability_of_default`: EDF
- `lgd_estimate`: LGD estimada

### ESG
- `esg_risk_score`: Score de risco ESG
- `climate_risk_score`: Risco climático

## Configuração

### Tesseract (OCR)

O Tesseract requer ficheiros de dados de idioma (`tessdata`).

**Instalação no Windows:**
```powershell
# Via Chocolatey
choco install tesseract

# Ou download manual de: https://github.com/UB-Mannheim/tesseract/wiki
```

**Instalação no Linux:**
```bash
sudo apt-get install tesseract-ocr
sudo apt-get install tesseract-ocr-por  # Português
```

**Docker:**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0
RUN apt-get update && apt-get install -y \
    tesseract-ocr \
    tesseract-ocr-por \
    && rm -rf /var/lib/apt/lists/*
```

**Path dos dados Tesseract:**

Por defeito, o serviço procura em `tessdata/`. Para alterar:

```csharp
// DependencyInjection.cs
services.AddScoped<IDocumentOcrService>(_ => new TesseractOcrService("/usr/share/tesseract-ocr/5/tessdata"));
```

### Ollama (LLM)

O parsing usa o Ollama já configurado no CreditAI:

```json
{
  "Ollama": {
    "Enabled": true,
    "BaseUrl": "http://192.168.68.67:11434",
    "Model": "qwen3.5:9b",
    "Temperature": 0.1
  }
}
```

## Integração com Entrada Manual

Os dados extraídos podem ser submetidos diretamente ao sistema de entrada manual:

```bash
# 1. Upload e processar documento
curl -X POST "/api/documents/{requestId}/process" \
  -F "file=@documento.pdf" \
  -F "sourceKey=Citius" \
  -F "segment=Sme"

# 2. Revisar campos extraídos (UI/analista)

# 3. Submeter para o sistema
curl -X POST "/api/manual-data/{requestId}/submit" \
  -H "Content-Type: application/json" \
  -d '{
    "sourceKey": "Citius",
    "enteredBy": "analista@example.pt",
    "justification": "Extraído automaticamente via OCR - revisão manual concluída",
    "values": {
      "insolvency_proceedings_count": "0",
      "active_enforcement_count": "1",
      "total_debt_amount_eur": "15000"
    }
  }'
```

## Boas Práticas

### Qualidade do Documento
1. **Resolução mínima:** 300 DPI para documentos digitalizados
2. **Contraste:** Texto escuro em fundo claro
3. **Orientação:** Documentos na posição correta (não rotacionados)
4. **Formato:** Preferir PDF nativo sobre PDFs escaneados

### Validação dos Dados
1. **Sempre revisar:** Dados extraídos devem ser revisados por analista
2. **Confiança baixa:** Se `ocrConfidence < 0.7` ou `parsingConfidence < 0.5`, revisar com atenção
3. **Campos críticos:** Incidentes regulatórios e valores monetários devem ser sempre validados manualmente

### Performance
1. **Tamanho:** Documentos < 5 MB processam mais rápido
2. **Páginas:** PDFs com < 10 páginas são ideais
3. **Concorrência:** Limite de uploads simultâneos recomendado: 5

## Auditoria e Conformidade

Todo o processamento de documentos é auditado:

1. **Metadados capturados:**
   - Ficheiro original (nome, tamanho, hash)
   - Timestamp de upload
   - Analista responsável
   - Confiança OCR e parsing

2. **Rastreabilidade:**
   - Texto extraído é armazenado
   - Campos identificados pelo LLM são registados
   - Justificação de entrada manual obrigatória

3. **Conformidade:**
   - 100% on-premise (Tesseract + Ollama local)
   - Sem envio de dados para cloud
   - Conformidade com GDPR e regulação bancária

## Limitações

1. **OCR:**
   - Precisão depende da qualidade do documento
   - Documentos manuscritos têm baixa taxa de sucesso
   - Tabelas complexas podem não ser extraídas corretamente

2. **Parsing:**
   - LLM local pode não reconhecer formatos muito específicos
   - Documentos em idiomas não-português podem ter menor precisão
   - Documentos muito longos (>10 páginas) podem exceder contexto do LLM

3. **Formatos não suportados:**
   - Word/Excel (converter para PDF primeiro)
   - Imagens com marca d'água intensa
   - Documentos encriptados/protegidos

## Troubleshooting

### Erro: "Tesseract não encontrado"
**Solução:** Instalar Tesseract e garantir que `tessdata/` está acessível.

### Erro: "Nenhum texto extraído"
**Causas possíveis:**
- PDF encriptado
- Imagem de baixa qualidade
- Documento em branco

**Solução:** Verificar qualidade do documento, tentar converter para PNG de alta resolução.

### Baixa confiança no parsing
**Causas possíveis:**
- Formato de documento desconhecido
- Campos ausentes no documento
- LLM não reconheceu padrões

**Solução:** Revisar texto extraído, ajustar prompt do LLM se necessário, entrada manual direta.

## Roadmap

- [ ] Suporte a Azure Document Intelligence (OCR avançado)
- [ ] Extração de tabelas estruturadas
- [ ] Reconhecimento de assinaturas e carimbos
- [ ] Classificação automática de tipo de documento
- [ ] Suporte a múltiplas línguas (ES, EN, FR)
- [ ] Interface Blazor para upload drag-and-drop com preview
