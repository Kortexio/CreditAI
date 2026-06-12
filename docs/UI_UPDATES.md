# Atualizações da Interface (UI) - CreditAI

## Data: 2026-06-04

## Resumo

Este documento descreve as atualizações realizadas na interface de utilizador (UI) da aplicação CreditAI para corrigir lacunas identificadas e adicionar funcionalidades faltantes.

---

## ✅ 1. Formulário de Criação de Pedido - COMPLETO

### Localização
**Página:** `/requests` (`src/CreditAI.Web/Pages/Requests.razor`)

### Campos Adicionados

| Campo | Tipo | Obrigatório | Descrição |
|-------|------|-------------|-----------|
| **Mercado** | `ApplicantMarket` (enum) | ✅ Sim | Portugal ou Spain - routing para CIRBE |
| **Nome do requerente** | `string` | ✅ Sim | Nome da empresa ou pessoa física |
| **NIF/CIF** | `string` | ✅ Sim | Identificação fiscal (PT: 9 dígitos, ES: letra + 8 dígitos) |
| **Tipo de sujeito** | `SubjectType` (enum) | ✅ Sim | Natural (pessoa física) ou Company (empresa) |
| **Descrição de garantias** | `string` | ❌ Não | Hipoteca, penhor, aval, etc. |

### Validações Implementadas

1. **Nome do requerente:** Não pode ser vazio
2. **NIF/CIF:** Obrigatório e usado para routing PT/ES
3. **Mercado:** Define integrações condicionais (CIRBE para Spain)

### API Client Atualizado

- Método `CreateCreditRequestAsync` agora envia todos os campos obrigatórios
- Parâmetros adicionados: `subjectTaxId`, `applicantMarket`

---

## ✅ 2. Upload de Documentos (OCR + IA) - NOVO!

### Localização
**Página:** `/requests/{requestId}/upload-document` (`src/CreditAI.Web/Pages/DocumentUpload.razor`)

### Funcionalidades

#### Passo 1: Seleção de Fonte de Dados
Dropdown com as seguintes opções:
- **BDP CRC** - Central de Responsabilidades de Crédito
- **Citius** - Dados judiciais Portugal
- **World-Check** - Sanções AML
- **Moody's EDF** - Risco de default
- **ESG Ratings** - Ratings ambientais/sociais

#### Passo 2: Upload de Documento
- **Formatos suportados:** PDF, JPG, PNG, TIFF
- **Tamanho máximo:** 10MB
- **Validação:** Extensão e tamanho verificados antes do upload

#### Passo 3: OCR (Extração de Texto)
- **Tecnologia:** Tesseract OCR
- **Output:** Texto bruto extraído
- **Confiança:** Métrica de precisão (0-100%)
- **Visualização:** Opção de ver/ocultar texto extraído

#### Passo 4: Parsing com IA
- **Tecnologia:** Ollama (LLM local)
- **Campos extraídos:** Baseados em `ManualDataEntryPolicy`
- **Editáveis:** Analista pode corrigir valores antes de submeter

#### Passo 5: Submissão
- **Justificação obrigatória:** Auditoria e conformidade
- **Integração:** Dados submetidos via endpoint `/api/manual-data`
- **Resultado:** Mesma estrutura que entrada manual

### Pontos de Acesso

1. **Menu principal:** "Upload documentos"
2. **Página de Dados Manuais:** Botão "Upload documento (OCR + IA)"

### Experiência do Utilizador

```
1. Analista acede à página de dados manuais para um pedido
2. Clica em "Upload documento (OCR + IA)"
3. Seleciona a fonte de dados (ex: Citius)
4. Faz upload de PDF ou imagem
5. Sistema executa OCR automaticamente
6. IA extrai campos estruturados (ex: insolvency_proceedings_count)
7. Analista revisa e corrige se necessário
8. Adiciona justificação
9. Submete os dados
10. Pode processar outro documento ou retomar pipeline
```

---

## 🔧 Alterações Técnicas

### Ficheiros Modificados

#### 1. `src/CreditAI.Web/Pages/Requests.razor`
- Adicionados campos: `SubjectName`, `SubjectTaxId`, `SubjectType`, `ApplicantMarket`, `CollateralDescription`
- Validações para campos obrigatórios
- Modelo do formulário atualizado

#### 2. `src/CreditAI.Web/Services/CreditAiApiClient.cs`
- Método `CreateCreditRequestAsync` atualizado com novos parâmetros
- Novo método `ProcessDocumentAsync` para upload de documentos
- Adapter para resposta da API (`DocumentProcessingApiResult` → `ProcessDocumentResultDto`)

#### 3. `src/CreditAI.Web/Shared/NavMenu.razor`
- Link para página de upload de documentos

#### 4. `src/CreditAI.Web/Pages/ManualDataEntry.razor`
- Botão de acesso rápido para upload de documentos

### Ficheiros Criados

#### 1. `src/CreditAI.Web/Pages/DocumentUpload.razor`
- Componente completo de upload de documentos
- Suporte para OCR + IA parsing
- Interface de revisão e submissão

---

## 📊 Cobertura de Funcionalidades

### Antes das Atualizações

| Funcionalidade | Backend | API | UI |
|----------------|---------|-----|-----|
| Criação de pedido com NIF/Mercado | ✅ | ✅ | ❌ |
| Upload de documentos (OCR) | ✅ | ✅ | ❌ |
| Parsing de documentos (IA) | ✅ | ✅ | ❌ |
| Entrada manual de dados | ✅ | ✅ | ✅ |

### Depois das Atualizações

| Funcionalidade | Backend | API | UI |
|----------------|---------|-----|-----|
| Criação de pedido com NIF/Mercado | ✅ | ✅ | ✅ |
| Upload de documentos (OCR) | ✅ | ✅ | ✅ |
| Parsing de documentos (IA) | ✅ | ✅ | ✅ |
| Entrada manual de dados | ✅ | ✅ | ✅ |

---

## ✅ Status Final

### Formulário de Pedido
- ✅ Todos os campos obrigatórios implementados
- ✅ Validações client-side
- ✅ Integração com API completa

### Upload de Documentos
- ✅ Interface completa de upload
- ✅ OCR com visualização
- ✅ Parsing com IA
- ✅ Revisão e edição de dados
- ✅ Submissão integrada

### Navegação
- ✅ Menu principal atualizado
- ✅ Links diretos na página de dados manuais
- ✅ Fluxo de trabalho coeso

---

## 🚀 Próximos Passos (Opcional)

1. **Testes E2E:** Validar fluxo completo de upload de documento → parsing → submissão
2. **UX Melhorias:**
   - Drag & drop para upload
   - Preview do documento antes do OCR
   - Histórico de documentos processados por pedido
3. **Performance:**
   - Upload assíncrono com progress bar
   - Cache de resultados OCR

---

## 📝 Notas

- Todas as funcionalidades implementadas mantêm conformidade com RGPD
- OCR e IA são 100% on-premise (Tesseract + Ollama)
- Não há erros de linter
- Documentação atualizada em `docs/document-processing.md`
