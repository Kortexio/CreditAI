using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.DocumentProcessing;

/// <summary>
/// Implementação stub de OCR para testes/desenvolvimento.
/// Retorna dados simulados para demonstração.
/// </summary>
public sealed class StubOcrService : IDocumentOcrService
{
    public Task<OcrResult> ExtractTextAsync(Stream documentStream, string fileExtension, CancellationToken ct)
    {
        var extension = fileExtension.ToLowerInvariant().TrimStart('.');
        
        // Simular texto extraído baseado no tipo de documento
        var simulatedText = extension switch
        {
            "pdf" => SimulateCrcDocument(),
            "png" or "jpg" or "jpeg" => SimulateCitiusDocument(),
            "tiff" or "tif" => SimulateWorldCheckDocument(),
            _ => "Documento de teste sem conteúdo específico."
        };

        return Task.FromResult(new OcrResult(
            Success: true,
            ExtractedText: simulatedText,
            ErrorMessage: null,
            Confidence: 0.95));
    }

    private string SimulateCrcDocument()
    {
        return @"
BANCO DE PORTUGAL
CENTRAL DE RESPONSABILIDADES DE CRÉDITO
Data de Consulta: 04/06/2026

NIF: 503123456
Nome: Empresa Teste Lda

RESUMO DE RESPONSABILIDADES:
- Contratos Ativos: 3
- Crédito Total: €250.000
- Incidentes: Nenhum
- Última Atualização: 01/06/2026

DETALHES:
1. Conta à Ordem: €0
2. Empréstimo Habitação: €180.000
3. Crédito Automóvel: €25.000

OBSERVAÇÕES:
Sem incidentes registados nos últimos 24 meses.
Comportamento de pagamento regular.
";
    }

    private string SimulateCitiusDocument()
    {
        return @"
PORTAL CITIUS - MINISTÉRIO DA JUSTIÇA
Consulta de Processos Judiciais
Data: 04/06/2026

NIF Consultado: 503123456
Entidade: Empresa Teste Lda

RESULTADOS DA PESQUISA:

Processos de Insolvência: 0 (zero)
Processos de Execução: 0 (zero)
Processos Cíveis: 0 (zero)
Registos Criminais: Não aplicável (requer CRC do titular)

Sem processos judiciais em curso.

Data de Emissão: 04/06/2026 22:30
Referência: PT-CITIUS-2026-06-04-001
";
    }

    private string SimulateWorldCheckDocument()
    {
        return @"
REFINITIV WORLD-CHECK
AML SCREENING REPORT
Generated: 04-Jun-2026 22:30 UTC

Entity Name: Empresa Teste Lda
Tax ID: PT503123456
Country: Portugal

SCREENING RESULTS:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
Status: CLEAR ✓
Risk Score: 0/100
Matches Found: 0

LISTS CHECKED:
✓ OFAC SDN (US Treasury)
✓ UN Consolidated List
✓ EU Financial Sanctions
✓ UK HM Treasury
✓ Interpol Wanted
✓ PEP Database
✓ Adverse Media

PEP STATUS: Not a Politically Exposed Person
SANCTIONS: No sanctions identified
ADVERSE MEDIA: No negative news found

RECOMMENDATION: Proceed with standard due diligence

Report ID: WC-2026-06-04-503123456
Analyst: Automated Screening System
";
    }
}
