namespace CreditAI.Infrastructure.Secrets;

/// <summary>
/// Resolve segredos de Configuration ou Azure Key Vault (produção).
/// </summary>
public interface ISecretResolver
{
    Task<string?> GetSecretAsync(string secretName, CancellationToken ct = default);
}
