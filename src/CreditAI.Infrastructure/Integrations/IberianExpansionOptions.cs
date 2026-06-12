namespace CreditAI.Infrastructure.Integrations;

/// <summary>
/// Expansão ibérica: consulta CIRBE (Espanha) quando activada.
/// </summary>
public sealed class IberianExpansionOptions
{
    public const string SectionName = "Integrations:IberianExpansion";

    /// <summary>
    /// Quando true, pedidos com mercado ES consultam CIRBE em vez de CRC/BdP.
    /// </summary>
    public bool EnableSpainExpansion { get; set; }
}
