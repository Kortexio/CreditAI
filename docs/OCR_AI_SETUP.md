# 📄 OCR and AI Document Parsing Configuration

## ⚠️ Current Status

The application is using **STUB implementations** for OCR and document parsing.

**Operation:**
- ✅ Functional interface for document upload
- ✅ Simulated text extraction (demo data)
- ✅ Simulated AI parsing (keyword-based extraction)
- ✅ All flows work for testing and demonstrations

**Limitations:**
- ❌ Does not extract real text from PDFs/images
- ❌ Does not use real AI for intelligent parsing

---

## 🔧 Production Configuration

To use **real** data extraction, you need to install and configure:

### 1️⃣ Tesseract OCR (Text Extraction)

#### Windows Installation:

1. **Download the installer:**
   ```
   https://github.com/UB-Mannheim/tesseract/wiki
   ```
   - Choose the latest version (e.g., `tesseract-ocr-w64-setup-5.3.3.20231005.exe`)

2. **Install Tesseract:**
   - Run the installer
   - During installation, **select additional languages**: `Portuguese` (por)
   - Default path: `C:\Program Files\Tesseract-OCR\`

3. **Add to PATH (optional but recommended):**
   - Control Panel → System → Advanced settings → Environment Variables
   - Add `C:\Program Files\Tesseract-OCR` to `Path` variable

4. **Copy tessdata to project:**
   ```powershell
   # In CreditAI project root
   mkdir tessdata
   
   # Copy language files
   Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\por.traineddata" .\tessdata\
   Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\eng.traineddata" .\tessdata\
   ```

#### Linux/macOS Installation:

```bash
# Ubuntu/Debian
sudo apt-get install tesseract-ocr tesseract-ocr-por

# macOS
brew install tesseract tesseract-lang

# Copy tessdata
mkdir tessdata
cp /usr/share/tesseract-ocr/5/tessdata/por.traineddata ./tessdata/
```

---

### 2️⃣ Ollama (Local AI/LLM)

#### Windows Installation:

1. **Download Ollama:**
   ```
   https://ollama.ai/download/windows
   ```

2. **Install and start:**
   ```powershell
   # Ollama runs as a service
   # After installation, verify:
   ollama list
   ```

3. **Download recommended model:**
   ```powershell
   # Small and efficient parsing model (4GB)
   ollama pull llama3.2
   
   # OR larger model with better accuracy (7GB)
   ollama pull mistral
   ```

4. **Verify it's running:**
   ```powershell
   ollama list
   # Should show installed models
   
   curl http://localhost:11434/api/tags
   # Should return JSON with model list
   ```

#### Linux/macOS Installation:

```bash
# Download and installation
curl -fsSL https://ollama.ai/install.sh | sh

# Download model
ollama pull llama3.2

# Verify
ollama list
```

---

### 3️⃣ Activate Production Implementations

Edit `src/CreditAI.Infrastructure/DependencyInjection.cs`:

```csharp
// COMMENT OUT the STUB lines:
// services.AddScoped<IDocumentOcrService, StubOcrService>();
// services.AddScoped<IDocumentParsingService, StubDocumentParsingService>();

// UNCOMMENT the PRODUCTION lines:
services.AddScoped<IDocumentOcrService, TesseractOcrService>();
services.AddScoped<IDocumentParsingService, OllamaDocumentParsingService>();
```

---

### 4️⃣ Test the Configuration

```powershell
# 1. Restart the API
cd c:\Development\CreditAI\src\CreditAI.API
dotnet run

# 2. In browser, create a credit request
# 3. Go to "Upload documents"
# 4. Upload:
#    - PDF with text (e.g., bank statement, CRC certificate)
#    - Image with text (e.g., document screenshot)
# 5. Verify text is extracted correctly
# 6. Verify fields are identified automatically
```

---

## 📊 Comparison: Stub vs Production

| Aspect | Stub (Current) | Production (Tesseract + Ollama) |
|--------|---------------|-------------------------------|
| **Installation** | ✅ Ready (no dependencies) | ⚠️ Requires manual installation |
| **Document upload** | ✅ Works | ✅ Works |
| **Text extraction** | ⚠️ Simulated (fixed text) | ✅ **Real** (document OCR) |
| **AI parsing** | ⚠️ Simple regex | ✅ **Real AI** (context, inference) |
| **Accuracy** | ~60% (keywords) | ~85-95% (LLM) |
| **Offline** | ✅ Yes | ✅ Yes (both local) |
| **Cost** | €0 | €0 (after initial installation) |
| **Speed** | Instant | 2-5s per document |
| **Use for demo** | ✅ Perfect | ✅ Optional |
| **Production use** | ❌ Not recommended | ✅ Recommended |

---

## 🎯 Recommendation

### For Demonstrations/Tests:
- ✅ **Use STUB implementation** (current)
- Advantages: ready, fast, no dependencies
- Disadvantage: does not work with real documents

### For Production:
- ✅ **Install Tesseract + Ollama**
- Advantages: real extraction, intelligent AI, offline
- Investment: ~30 min initial setup

---

## 🐛 Troubleshooting

### "Tesseract engine not found"
```powershell
# Verify installation
Test-Path "C:\Program Files\Tesseract-OCR\tesseract.exe"

# Verify tessdata
Test-Path "c:\Development\CreditAI\tessdata\por.traineddata"

# If fails, recopy tessdata
Copy-Item "C:\Program Files\Tesseract-OCR\tessdata\*" .\tessdata\ -Force
```

### "Ollama connection refused"
```powershell
# Check if Ollama is running
Get-Process | Where-Object { $_.ProcessName -like "*ollama*" }

# Start manually (if needed)
ollama serve

# Test endpoint
curl http://localhost:11434/api/tags
```

### "LLM returned empty response"
```powershell
# Verify model is downloaded
ollama list

# Test model directly
ollama run llama3.2 "Hello, are you working?"

# If needed, re-download
ollama pull llama3.2
```

### Extracted text is in English
- Verify that `por.traineddata` is in tessdata/
- In `TesseractOcrService.cs` code, line 118, should be `"por"` (Portuguese)

---

## 📚 References

- **Tesseract OCR:** https://github.com/tesseract-ocr/tesseract
- **Ollama:** https://ollama.ai/
- **LLM Models:** https://ollama.ai/library
- **Tesseract.NET:** https://github.com/charlesw/tesseract

---

## ✅ Complete Setup Checklist

- [ ] Tesseract installed (`tesseract --version`)
- [ ] Portuguese language installed (`por.traineddata`)
- [ ] Tessdata copied to project (`./tessdata/por.traineddata`)
- [ ] Ollama installed (`ollama --version`)
- [ ] Model downloaded (`ollama list` shows llama3.2 or mistral)
- [ ] Ollama running (`curl http://localhost:11434/api/tags`)
- [ ] `DependencyInjection.cs` updated (production implementations)
- [ ] API restarted
- [ ] Test with real document → text extracted correctly
- [ ] Test with real document → fields identified by AI

---

**Current Status:** ✅ Application functional with STUB implementations  
**Next Step:** Install Tesseract + Ollama for real extraction (optional)
