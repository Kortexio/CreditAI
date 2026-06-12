namespace CreditAI.Application.Abstractions;

/// <summary>
/// Serviço de OCR (Optical Character Recognition) para extrair texto de documentos.
/// </summary>
public interface IDocumentOcrService
{
    Task<OcrResult> ExtractTextAsync(Stream documentStream, string fileExtension, CancellationToken ct);
}

public sealed record OcrResult(
    bool Success,
    string ExtractedText,
    string? ErrorMessage = null,
    double Confidence = 0.0);
