# 📄 Configuração de OCR e AI Document Parsing

## ⚠️ Estado Atual

A aplicação está usando **implementações STUB** para OCR e parsing de documentos.

**Funcionamento:**
- ✅ Interface funcional para upload de documentos
- ✅ Simulação de extração de texto (dados de demonstração)
- ✅ Simulação de parsing com IA (extração baseada em palavras-chave)
- ✅ Todos os fluxos funcionam para testes e demonstrações

**Limitações:**
- ❌ Não extrai texto real de PDFs/imagens
- ❌ Não usa IA real para parsing inteligente

---

## 🔧 Configuração para Produção

Para usar **extração real** de dados, é necessário instalar e configurar:

### 1️⃣ Tesseract OCR (Extração de Texto)

#### Instalação no Windows:

1. **Baixar o instalador:**
   ```
   https://github.com/UB-Mannheim/tesseract/wiki
   ```
   - Escolher a versão mais recente (ex: `tesseract-ocr-w64-setup-5.3.3.20231005.exe`)

2. **Instalar Tesseract:**
   - Executar o instalador
   - Durante a instalação, **selecionar idiomas adicionais**: `Portuguese` (por)
   - Caminho padrão: `C:\Program Files\Tesseract-OCR\`

3. **Adicionar ao PATH (opcional mas recomendado):**
   - Painel de Controle → Sistema → Configurações avançadas → Variáveis de Ambiente
   - Adicionar `C:\Program Files\Tesseract-OCR` à variável `Path`

4. **Copiar tessdata para o projeto:**
   ```powershell
   # Na raiz do projeto CreditAI
   mkdir tessdata
   
   # Copiar arquivos de idioma
   Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\por.traineddata" .\tessdata\
   Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\eng.traineddata" .\tessdata\
   ```

#### Instalação no Linux/macOS:

```bash
# Ubuntu/Debian
sudo apt-get install tesseract-ocr tesseract-ocr-por

# macOS
brew install tesseract tesseract-lang

# Copiar tessdata
mkdir tessdata
cp /usr/share/tesseract-ocr/5/tessdata/por.traineddata ./tessdata/
```

---

### 2️⃣ Ollama (AI/LLM Local)

#### Instalação no Windows:

1. **Baixar Ollama:**
   ```
   https://ollama.ai/download/windows
   ```

2. **Instalar e iniciar:**
   ```powershell
   # Ollama roda como serviço
   # Após instalação, verificar:
   ollama list
   ```

3. **Baixar modelo recomendado:**
   ```powershell
   # Modelo pequeno e eficiente para parsing (4GB)
   ollama pull llama3.2
   
   # OU modelo maior com melhor precisão (7GB)
   ollama pull mistral
   ```

4. **Verificar que está rodando:**
   ```powershell
   ollama list
   # Deve mostrar os modelos instalados
   
   curl http://localhost:11434/api/tags
   # Deve retornar JSON com lista de modelos
   ```

#### Instalação no Linux/macOS:

```bash
# Download e instalação
curl -fsSL https://ollama.ai/install.sh | sh

# Baixar modelo
ollama pull llama3.2

# Verificar
ollama list
```

---

### 3️⃣ Ativar Implementações de Produção

Editar `src/CreditAI.Infrastructure/DependencyInjection.cs`:

```csharp
// COMENTAR as linhas STUB:
// services.AddScoped<IDocumentOcrService, StubOcrService>();
// services.AddScoped<IDocumentParsingService, StubDocumentParsingService>();

// DESCOMENTAR as linhas de PRODUÇÃO:
services.AddScoped<IDocumentOcrService, TesseractOcrService>();
services.AddScoped<IDocumentParsingService, OllamaDocumentParsingService>();
```

---

### 4️⃣ Testar a Configuração

```powershell
# 1. Reiniciar a API
cd c:\Development\CreditAI\src\CreditAI.API
dotnet run

# 2. No navegador, criar um pedido de crédito
# 3. Ir para "Upload documentos"
# 4. Fazer upload de:
#    - PDF com texto (ex: extrato bancário, certidão CRC)
#    - Imagem com texto (ex: screenshot de documento)
# 5. Verificar que o texto é extraído corretamente
# 6. Verificar que campos são identificados automaticamente
```

---

## 📊 Comparação: Stub vs Produção

| Aspecto | Stub (Atual) | Produção (Tesseract + Ollama) |
|---------|--------------|-------------------------------|
| **Instalação** | ✅ Pronta (sem dependências) | ⚠️ Requer instalação manual |
| **Upload de documentos** | ✅ Funciona | ✅ Funciona |
| **Extração de texto** | ⚠️ Simulada (texto fixo) | ✅ **Real** (OCR do documento) |
| **Parsing com IA** | ⚠️ Regex simples | ✅ **IA real** (contexto, inferência) |
| **Precisão** | ~60% (palavras-chave) | ~85-95% (LLM) |
| **Offline** | ✅ Sim | ✅ Sim (ambos locais) |
| **Custo** | €0 | €0 (após instalação inicial) |
| **Velocidade** | Instantâneo | 2-5s por documento |
| **Uso para demo** | ✅ Perfeito | ✅ Opcional |
| **Uso em produção** | ❌ Não recomendado | ✅ Recomendado |

---

## 🎯 Recomendação

### Para Demonstrações/Testes:
- ✅ **Usar implementação STUB** (atual)
- Vantagens: pronto, rápido, sem dependências
- Desvantagem: não funciona com documentos reais

### Para Produção:
- ✅ **Instalar Tesseract + Ollama**
- Vantagens: extração real, IA inteligente, offline
- Investimento: ~30 min de setup inicial

---

## 🐛 Troubleshooting

### "Tesseract engine not found"
```powershell
# Verificar instalação
Test-Path "C:\Program Files\Tesseract-OCR\tesseract.exe"

# Verificar tessdata
Test-Path "c:\Development\CreditAI\tessdata\por.traineddata"

# Se falhar, recopiar tessdata
Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\*" .\tessdata\ -Force
```

### "Ollama connection refused"
```powershell
# Verificar se Ollama está rodando
Get-Process | Where-Object { $_.ProcessName -like "*ollama*" }

# Iniciar manualmente (se necessário)
ollama serve

# Testar endpoint
curl http://localhost:11434/api/tags
```

### "LLM retornou resposta vazia"
```powershell
# Verificar que modelo está baixado
ollama list

# Testar modelo diretamente
ollama run llama3.2 "Olá, você está funcionando?"

# Se necessário, re-baixar
ollama pull llama3.2
```

### Texto extraído está em inglês
- Verificar que `por.traineddata` está no tessdata/
- No código `TesseractOcrService.cs`, linha 118, deve estar `"por"` (português)

---

## 📚 Referências

- **Tesseract OCR:** https://github.com/tesseract-ocr/tesseract
- **Ollama:** https://ollama.ai/
- **Modelos LLM:** https://ollama.ai/library
- **Tesseract.NET:** https://github.com/charlesw/tesseract

---

## ✅ Checklist de Setup Completo

- [ ] Tesseract instalado (`tesseract --version`)
- [ ] Idioma português instalado (`por.traineddata`)
- [ ] Tessdata copiado para projeto (`./tessdata/por.traineddata`)
- [ ] Ollama instalado (`ollama --version`)
- [ ] Modelo baixado (`ollama list` mostra llama3.2 ou mistral)
- [ ] Ollama rodando (`curl http://localhost:11434/api/tags`)
- [ ] `DependencyInjection.cs` atualizado (implementações de produção)
- [ ] API reiniciada
- [ ] Teste com documento real → texto extraído corretamente
- [ ] Teste com documento real → campos identificados pela IA

---

**Status Atual:** ✅ Aplicação funcional com implementações STUB  
**Próximo Passo:** Instalar Tesseract + Ollama para extração real (opcional)
