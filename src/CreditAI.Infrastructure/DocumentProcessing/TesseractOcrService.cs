using System.Diagnostics;
using CreditAI.Application.Abstractions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using Tesseract;

namespace CreditAI.Infrastructure.DocumentProcessing;

/// <summary>
/// Implementação de OCR usando Tesseract (open-source).
/// Suporta PDFs (via Poppler) e imagens (PNG, JPG, TIFF).
/// </summary>
public sealed class TesseractOcrService : IDocumentOcrService
{
    private readonly string _tessDataPath;

    public TesseractOcrService(string tessDataPath = "tessdata")
    {
        _tessDataPath = tessDataPath;
    }

    public async Task<OcrResult> ExtractTextAsync(Stream documentStream, string fileExtension, CancellationToken ct)
    {
        try
        {
            var extension = fileExtension.ToLowerInvariant().TrimStart('.');

            if (extension == "pdf")
            {
                return await ExtractTextFromPdfAsync(documentStream, ct);
            }

            if (extension is "png" or "jpg" or "jpeg" or "tiff" or "tif" or "bmp")
            {
                return await ExtractTextFromImageAsync(documentStream, ct);
            }

            return new OcrResult(false, string.Empty, $"Formato não suportado: {fileExtension}");
        }
        catch (Exception ex)
        {
            return new OcrResult(false, string.Empty, $"Erro no OCR: {ex.Message}");
        }
    }

    private async Task<OcrResult> ExtractTextFromPdfAsync(Stream pdfStream, CancellationToken ct)
    {
        var tempPdf = Path.Combine(Path.GetTempPath(), $"ocr_{Guid.NewGuid()}.pdf");
        var tempDir = Path.Combine(Path.GetTempPath(), $"ocr_pages_{Guid.NewGuid()}");

        try
        {
            Directory.CreateDirectory(tempDir);
            await using (var file = File.Create(tempPdf))
            {
                pdfStream.Position = 0;
                await pdfStream.CopyToAsync(file, ct);
            }

            var popplerBin = FindPopplerBin();
            if (popplerBin is not null)
            {
                var embeddedText = await TryExtractEmbeddedPdfTextAsync(tempPdf, popplerBin, ct);
                if (!string.IsNullOrWhiteSpace(embeddedText))
                {
                    return new OcrResult(true, embeddedText.Trim(), null, 0.98);
                }

                var ocrText = await OcrPdfPagesAsync(tempPdf, tempDir, popplerBin, ct);
                if (!string.IsNullOrWhiteSpace(ocrText))
                {
                    return new OcrResult(true, ocrText.Trim(), null, 0.85);
                }
            }

            return new OcrResult(
                false,
                string.Empty,
                popplerBin is null
                    ? "Poppler não encontrado. Instale Poppler para OCR de PDFs."
                    : "Nenhum texto extraído do PDF",
                0.0);
        }
        catch (Exception ex)
        {
            return new OcrResult(false, string.Empty, $"Erro ao processar PDF: {ex.Message}");
        }
        finally
        {
            if (File.Exists(tempPdf))
                File.Delete(tempPdf);

            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private async Task<string?> TryExtractEmbeddedPdfTextAsync(string pdfPath, string popplerBin, CancellationToken ct)
    {
        var pdftotext = Path.Combine(popplerBin, "pdftotext.exe");
        if (!File.Exists(pdftotext))
            return null;

        var outputPath = Path.ChangeExtension(pdfPath, ".txt");
        try
        {
            var exitCode = await RunProcessAsync(
                pdftotext,
                [$"-layout", pdfPath, outputPath],
                ct);

            if (exitCode != 0 || !File.Exists(outputPath))
                return null;

            var text = await File.ReadAllTextAsync(outputPath, ct);
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    private async Task<string?> OcrPdfPagesAsync(string pdfPath, string outputDir, string popplerBin, CancellationToken ct)
    {
        var pdftoppm = Path.Combine(popplerBin, "pdftoppm.exe");
        if (!File.Exists(pdftoppm))
            return null;

        var prefix = Path.Combine(outputDir, "page");
        var exitCode = await RunProcessAsync(
            pdftoppm,
            ["-png", "-r", "300", pdfPath, prefix],
            ct);

        if (exitCode != 0)
            return null;

        var pageImages = Directory.GetFiles(outputDir, "page-*.png")
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (pageImages.Count == 0)
            return null;

        var allText = new System.Text.StringBuilder();
        var totalConfidence = 0.0;

        foreach (var pageImage in pageImages)
        {
            ct.ThrowIfCancellationRequested();
            await using var stream = File.OpenRead(pageImage);
            var pageResult = await ExtractTextFromImageAsync(stream, ct);
            if (pageResult.Success && !string.IsNullOrWhiteSpace(pageResult.ExtractedText))
            {
                allText.AppendLine(pageResult.ExtractedText);
                totalConfidence += pageResult.Confidence;
            }
        }

        return allText.Length == 0 ? null : allText.ToString();
    }

    private async Task<OcrResult> ExtractTextFromImageAsync(Stream imageStream, CancellationToken ct)
    {
        try
        {
            using var image = await Image.LoadAsync(imageStream, ct);

            image.Mutate(x => x
                .Grayscale()
                .Contrast(1.2f));

            var tempPath = Path.Combine(Path.GetTempPath(), $"ocr_{Guid.NewGuid()}.png");
            try
            {
                await image.SaveAsPngAsync(tempPath, ct);

                using var engine = new TesseractEngine(_tessDataPath, "por", EngineMode.Default);
                using var img = Pix.LoadFromFile(tempPath);
                using var result = engine.Process(img);

                var text = result.GetText().Trim();
                var confidence = result.GetMeanConfidence();

                if (string.IsNullOrWhiteSpace(text))
                {
                    return new OcrResult(false, string.Empty, "Nenhum texto reconhecido na imagem", confidence);
                }

                return new OcrResult(true, text, null, confidence);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }
        catch (Exception ex)
        {
            return new OcrResult(false, string.Empty, $"Erro ao processar imagem: {ex.Message}");
        }
    }

    private static async Task<int> RunProcessAsync(string fileName, IReadOnlyList<string> args, CancellationToken ct)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        foreach (var arg in args)
            process.StartInfo.ArgumentList.Add(arg);

        process.Start();
        await process.WaitForExitAsync(ct);
        return process.ExitCode;
    }

    private static string? FindPopplerBin()
    {
        var envPath = Environment.GetEnvironmentVariable("POPPLER_PATH");
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(Path.Combine(envPath, "pdftoppm.exe")))
            return envPath;

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var wingetRoot = Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");
        if (Directory.Exists(wingetRoot))
        {
            var pdftoppm = Directory.GetFiles(wingetRoot, "pdftoppm.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (pdftoppm is not null)
                return Path.GetDirectoryName(pdftoppm);
        }

        var programFilesCandidates = new[]
        {
            @"C:\Program Files\poppler\Library\bin",
            @"C:\poppler\Library\bin"
        };

        foreach (var candidate in programFilesCandidates)
        {
            if (File.Exists(Path.Combine(candidate, "pdftoppm.exe")))
                return candidate;
        }

        return null;
    }
}
