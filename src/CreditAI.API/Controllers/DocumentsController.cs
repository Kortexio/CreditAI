using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public sealed class DocumentsController : ControllerBase
{
    private readonly IDocumentOcrService _ocrService;
    private readonly IDocumentParsingService _parsingService;
    private readonly IDocumentExtractionService _extractionService;
    private readonly ILogger<DocumentsController> _logger;

    private static readonly string[] AllowedExtensions = { ".pdf", ".png", ".jpg", ".jpeg", ".tiff", ".tif", ".bmp" };
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;

    public DocumentsController(
        IDocumentOcrService ocrService,
        IDocumentParsingService parsingService,
        IDocumentExtractionService extractionService,
        ILogger<DocumentsController> logger)
    {
        _ocrService = ocrService;
        _parsingService = parsingService;
        _extractionService = extractionService;
        _logger = logger;
    }

    [HttpPost("{requestId:guid}/process")]
    [Authorize(Policy = "CreditWrite")]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<ActionResult<DocumentProcessingResult>> ProcessDocument(
        Guid requestId,
        [FromForm] ProcessDocumentRequest request,
        CancellationToken ct)
    {
        if (request.File == null || request.File.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Ficheiro inválido",
                Detail = "Nenhum ficheiro foi enviado",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var extension = Path.GetExtension(request.File.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Formato não suportado",
                Detail = $"Apenas são permitidos: {string.Join(", ", AllowedExtensions)}",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.File.Length > MaxFileSizeBytes)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Ficheiro muito grande",
                Detail = $"Tamanho máximo: {MaxFileSizeBytes / (1024 * 1024)} MB",
                Status = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            var sourceKey = ManualDataEntryPolicy.NormalizeSourceKey(request.SourceKey);

            _logger.LogInformation(
                "Iniciando OCR para documento {FileName} (request {RequestId}, source {SourceKey})",
                request.File.FileName, requestId, sourceKey);

            OcrResult ocrResult;
            using (var stream = request.File.OpenReadStream())
            {
                ocrResult = await _ocrService.ExtractTextAsync(stream, extension, ct);
            }

            if (!ocrResult.Success || string.IsNullOrWhiteSpace(ocrResult.ExtractedText))
            {
                return Ok(new DocumentProcessingResult(
                    Success: false,
                    ExtractionId: null,
                    SourceKey: sourceKey,
                    ExtractedText: string.Empty,
                    ExtractedFields: new Dictionary<string, string>(),
                    ErrorMessage: ocrResult.ErrorMessage ?? "Não foi possível extrair texto do documento",
                    OcrConfidence: 0.0,
                    ParsingConfidence: 0.0));
            }

            var parsingResult = await _parsingService.ParseAsync(
                ocrResult.ExtractedText,
                sourceKey,
                request.Segment,
                ct);

            if (parsingResult.ErrorMessage is not null && parsingResult.Confidence <= 0)
            {
                _logger.LogWarning(
                    "Parsing sem campos para {FileName}: {Reason}",
                    request.File.FileName, parsingResult.ErrorMessage);
            }
            else if (parsingResult.Confidence > 0)
            {
                _logger.LogInformation(
                    "Parsing concluído para {FileName}: {FieldCount} campos (confiança {Confidence:P0})",
                    request.File.FileName, parsingResult.ExtractedFields.Count, parsingResult.Confidence);
            }

            var fields = parsingResult.ExtractedFields.Count > 0
                ? parsingResult.ExtractedFields
                : ManualDataEntryPolicy.FieldDefinitions(sourceKey)
                    .ToDictionary(f => f.Key, _ => string.Empty);

            var saved = await _extractionService.SaveProcessingResultAsync(
                new SaveDocumentExtractionCommand(
                    requestId,
                    sourceKey,
                    request.File.FileName,
                    ocrResult.ExtractedText,
                    fields,
                    ocrResult.Confidence,
                    parsingResult.Confidence,
                    parsingResult.ErrorMessage),
                ct);

            return Ok(new DocumentProcessingResult(
                Success: true,
                ExtractionId: saved.Id,
                SourceKey: sourceKey,
                ExtractedText: ocrResult.ExtractedText,
                ExtractedFields: saved.ExtractedFields,
                ErrorMessage: parsingResult.ErrorMessage,
                OcrConfidence: ocrResult.Confidence,
                ParsingConfidence: parsingResult.Confidence));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar documento {FileName}", request.File.FileName);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Erro no processamento",
                Detail = "Erro interno ao processar o documento",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    [HttpGet("{requestId:guid}/extractions")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<DocumentExtractionDto>>> ListExtractions(
        Guid requestId,
        CancellationToken ct)
    {
        var items = await _extractionService.ListByRequestAsync(requestId, ct);
        return Ok(items);
    }

    [HttpGet("extractions/{extractionId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<DocumentExtractionDto>> GetExtraction(Guid extractionId, CancellationToken ct)
    {
        var item = await _extractionService.GetAsync(extractionId, ct);
        return item is null
            ? NotFound(new ProblemDetails { Title = "Extração não encontrada", Status = StatusCodes.Status404NotFound })
            : Ok(item);
    }

    [HttpPut("extractions/{extractionId:guid}")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<DocumentExtractionDto>> UpdateExtraction(
        Guid extractionId,
        [FromBody] UpdateDocumentExtractionRequest body,
        CancellationToken ct)
    {
        try
        {
            var updated = await _extractionService.UpdateFieldsAsync(
                new UpdateDocumentExtractionCommand(extractionId, body.ExtractedText, body.ExtractedFields),
                ct);
            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Atualização inválida", Detail = ex.Message, Status = StatusCodes.Status400BadRequest });
        }
    }

    [HttpPost("extractions/{extractionId:guid}/submit")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<DocumentExtractionDto>> SubmitExtraction(
        Guid extractionId,
        [FromBody] SubmitDocumentExtractionRequest body,
        CancellationToken ct)
    {
        try
        {
            var submitted = await _extractionService.SubmitAsync(
                new SubmitDocumentExtractionCommand(
                    extractionId,
                    body.EnteredBy,
                    body.Justification,
                    body.ExtractedFields),
                ct);
            return Ok(submitted);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Submissão inválida", Detail = ex.Message, Status = StatusCodes.Status400BadRequest });
        }
    }

    [HttpPost("extract-text")]
    [Authorize(Policy = "CreditWrite")]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<ActionResult<OcrOnlyResult>> ExtractText([FromForm] IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new ProblemDetails { Title = "Ficheiro inválido", Status = StatusCodes.Status400BadRequest });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return BadRequest(new ProblemDetails { Title = "Formato não suportado", Status = StatusCodes.Status400BadRequest });

        OcrResult ocrResult;
        using (var stream = file.OpenReadStream())
            ocrResult = await _ocrService.ExtractTextAsync(stream, extension, ct);

        return Ok(new OcrOnlyResult(
            ocrResult.Success,
            ocrResult.ExtractedText,
            ocrResult.ErrorMessage,
            ocrResult.Confidence));
    }
}

public sealed record ProcessDocumentRequest(IFormFile File, string SourceKey, string Segment);

public sealed record DocumentProcessingResult(
    bool Success,
    Guid? ExtractionId,
    string SourceKey,
    string ExtractedText,
    IReadOnlyDictionary<string, string> ExtractedFields,
    string? ErrorMessage,
    double OcrConfidence,
    double ParsingConfidence);

public sealed record UpdateDocumentExtractionRequest(
    string ExtractedText,
    IReadOnlyDictionary<string, string> ExtractedFields);

public sealed record SubmitDocumentExtractionRequest(
    string EnteredBy,
    string Justification,
    IReadOnlyDictionary<string, string> ExtractedFields);

public sealed record OcrOnlyResult(
    bool Success,
    string ExtractedText,
    string? ErrorMessage,
    double Confidence);
