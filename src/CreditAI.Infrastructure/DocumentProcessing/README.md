# Document Processing - OCR + AI Parsing

Sistema de processamento automático de documentos para CreditAI.

## Componentes

### TesseractOcrService
Extrai texto de PDFs e imagens usando Tesseract OCR (open-source).

- **Entrada:** PDF, PNG, JPG, TIFF, BMP
- **Saída:** Texto extraído + confiança
- **Tecnologia:** Tesseract 5.x, PdfSharpCore, ImageSharp
- **On-premise:** 100% local, sem cloud

### OllamaDocumentParsingService
Parsing inteligente de texto usando LLM local (Ollama).

- **Entrada:** Texto bruto + fonte de dados + segmento
- **Saída:** Campos estruturados (JSON)
- **Tecnologia:** Ollama (Qwen 3.5)
- **On-premise:** 100% local, conformidade regulatória

## Uso via API

```bash
# Processar documento completo (OCR + Parsing)
POST /api/documents/{requestId}/process
  - file: documento.pdf
  - sourceKey: "Citius"
  - segment: "Sme"

# Apenas extração de texto
POST /api/documents/extract-text
  - file: documento.pdf
```

## Fontes Suportadas

Qualquer fonte configurada em `ManualDataEntryPolicy`:
- CRC / CIRBE (regulatório)
- Citius (judicial)
- World-Check (AML)
- Yapily (Open Banking)
- Orbis / SABI (financeiro)
- Moody's EDF
- ESG

## Configuração

### Tesseract
Requer instalação separada e `tessdata/` com idioma português.

**Windows:** `choco install tesseract`  
**Linux:** `apt-get install tesseract-ocr tesseract-ocr-por`  
**Docker:** Ver `docs/document-processing.md`

### Ollama
Usa configuração existente do CreditAI:

```json
{
  "Ollama": {
    "Enabled": true,
    "BaseUrl": "http://localhost:11434",
    "Model": "qwen3.5:9b"
  }
}
```

## Fluxo

```
Upload → OCR → Texto bruto → LLM Parsing → Campos estruturados → Entrada manual
```

## Limitações

- Max 10 MB por ficheiro
- Requer revisão manual (confiança < 100%)
- Documentos manuscritos: baixa precisão
- PDFs encriptados: não suportados

## Documentação

Ver `docs/document-processing.md` para detalhes completos.
