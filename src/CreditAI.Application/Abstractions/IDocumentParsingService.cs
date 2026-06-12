namespace CreditAI.Application.Abstractions;

/// <summary>
/// Serviço de parsing inteligente de documentos usando LLM para extrair dados estruturados.
/// </summary>
public interface IDocumentParsingService
{
    Task<DocumentParsingResult> ParseAsync(
        string extractedText,
        string sourceKey,
        string segment,
        CancellationToken ct);
}

public sealed record DocumentParsingResult(
    bool Success,
    string SourceKey,
    IReadOnlyDictionary<string, string> ExtractedFields,
    string? ErrorMessage = null,
    double Confidence = 0.0);
