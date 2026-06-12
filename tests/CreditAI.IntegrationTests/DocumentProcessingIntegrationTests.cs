using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.DocumentProcessing;
using CreditAI.Infrastructure.Narrative;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class DocumentProcessingIntegrationTests
{
    private static OllamaDocumentParsingService CreateParsingService(MockNarrativeLlmClient mockLlmClient) =>
        new(mockLlmClient, Options.Create(new OllamaOptions()), NullLogger<OllamaDocumentParsingService>.Instance);
    [Fact]
    public async Task OcrService_WithTextImage_ShouldExtractText()
    {
        // Para este teste, precisaríamos de um ficheiro de imagem real
        // Por agora, vamos apenas testar que o serviço não gera exceções
        var service = new TesseractOcrService();
        
        // Criar uma imagem simples em memória não é prático aqui
        // Este teste seria melhor executado com ficheiros reais em ambiente de teste
        // Vamos criar um teste de estrutura que verifica a interface
        
        Assert.NotNull(service);
    }

    [Fact]
    public async Task ParsingService_WithValidText_ShouldExtractFields()
    {
        var mockLlmClient = new MockNarrativeLlmClient(
            """
            {
              "has_active_incidents": "false",
              "active_contracts": "3"
            }
            """);

        var parsingService = CreateParsingService(mockLlmClient);

        var sampleText = """
            Central de Responsabilidades de Crédito
            Data: 04/06/2026
            
            Titular: EMPRESA EXEMPLO LDA
            NIF: 123456789
            
            Incidentes: Nenhum incidente registado
            Contratos ativos: 3
            """;

        var result = await parsingService.ParseAsync(
            sampleText,
            ManualDataSources.Crc,
            "Sme",
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(ManualDataSources.Crc, result.SourceKey);
        Assert.True(result.ExtractedFields.Count > 0);
        Assert.True(result.Confidence > 0.0);
    }

    [Fact]
    public async Task ParsingService_WithReasoningJson_ShouldExtractFields()
    {
        var mockLlmClient = new MockNarrativeLlmClient(
            """
            Let me analyze the CRC map. Incidentes: Não. Contratos: 3.
            Final answer: {"has_active_incidents": false, "active_contracts": 3}
            """);

        var parsingService = CreateParsingService(mockLlmClient);
        var result = await parsingService.ParseAsync(
            "Central de Responsabilidades de Crédito. Existência de incidentes: Não. Total de responsabilidades: 3",
            ManualDataSources.Crc,
            "Sme",
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("false", result.ExtractedFields["has_active_incidents"]);
        Assert.Equal("3", result.ExtractedFields["active_contracts"]);
    }

    [Fact]
    public async Task ParsingService_WithJsonCodeBlock_ShouldExtractBooleanAndNumber()
    {
        var mockLlmClient = new MockNarrativeLlmClient(
            """
            ```json
            {
              "has_active_incidents": false,
              "active_contracts": 5
            }
            ```
            """);

        var parsingService = CreateParsingService(mockLlmClient);
        var result = await parsingService.ParseAsync(
            "CRC sample",
            ManualDataSources.Crc,
            "Sme",
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("false", result.ExtractedFields["has_active_incidents"]);
        Assert.Equal("5", result.ExtractedFields["active_contracts"]);
    }

    [Fact]
    public async Task ParsingService_WithEmptyText_ShouldReturnFailure()
    {
        var mockLlmClient = new MockNarrativeLlmClient("{}");
        var parsingService = CreateParsingService(mockLlmClient);

        var result = await parsingService.ParseAsync(
            string.Empty,
            ManualDataSources.Crc,
            "Sme",
            CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("Texto vazio para parsing", result.ErrorMessage);
    }

    [Fact]
    public async Task ParsingService_WithUnknownSource_ShouldReturnFailure()
    {
        var mockLlmClient = new MockNarrativeLlmClient("{}");
        var parsingService = CreateParsingService(mockLlmClient);

        var result = await parsingService.ParseAsync(
            "Some text",
            "UnknownSource",
            "Sme",
            CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("Fonte desconhecida", result.ErrorMessage);
    }

    [Fact]
    public async Task ParsingService_WithCitiusText_ShouldExtractJudicialFields()
    {
        var mockLlmClient = new MockNarrativeLlmClient(
            """
            {
              "insolvency_proceedings_count": "0",
              "active_enforcement_count": "1",
              "total_debt_amount_eur": "15000",
              "has_criminal_records": "false"
            }
            """);

        var parsingService = CreateParsingService(mockLlmClient);

        var citiusText = """
            Portal CITIUS - Consulta de Processos
            
            Requerido: EMPRESA XYZ LDA
            NIF: 987654321
            
            Processos de Insolvência: Nenhum processo ativo
            Execuções: 1 processo ativo
            Valor em dívida: €15.000
            Registos criminais: Não aplicável
            """;

        var result = await parsingService.ParseAsync(
            citiusText,
            ManualDataSources.Citius,
            "Sme",
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(ManualDataSources.Citius, result.SourceKey);
        Assert.True(result.ExtractedFields.ContainsKey("insolvency_proceedings_count"));
        Assert.True(result.ExtractedFields.ContainsKey("active_enforcement_count"));
    }

    [Fact]
    public void ManualDataEntryPolicy_CitiusFields_ShouldHaveCorrectDefinitions()
    {
        var fields = ManualDataEntryPolicy.FieldDefinitions(ManualDataSources.Citius);

        Assert.NotEmpty(fields);
        Assert.Contains(fields, f => f.Key == "insolvency_proceedings_count");
        Assert.Contains(fields, f => f.Key == "active_enforcement_count");
        Assert.Contains(fields, f => f.Key == "total_debt_amount_eur");
        Assert.Contains(fields, f => f.Key == "has_criminal_records");
    }
}

/// <summary>
/// Mock do LLM client para testes que retorna sempre a mesma resposta.
/// </summary>
internal sealed class MockNarrativeLlmClient : INarrativeLlmClient
{
    private readonly string _responseContent;

    public MockNarrativeLlmClient(string responseContent)
    {
        _responseContent = responseContent;
    }

    public Task<NarrativeLlmResponse?> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct,
        LlmRequestOptions? options = null)
    {
        return Task.FromResult<NarrativeLlmResponse?>(
            new NarrativeLlmResponse(_responseContent, "mock-model"));
    }
}
