namespace CreditAI.Application.Abstractions;

public sealed class WorldCheckScreeningUnavailableException : Exception
{
    public WorldCheckScreeningUnavailableException(Guid requestId, string providerReference)
        : base($"World-Check indisponivel ({providerReference}).")
    {
        RequestId = requestId;
        ProviderReference = providerReference;
    }

    public Guid RequestId { get; }
    public string ProviderReference { get; }
}
