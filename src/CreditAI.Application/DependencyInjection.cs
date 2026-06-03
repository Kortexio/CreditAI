using Microsoft.Extensions.DependencyInjection;

namespace CreditAI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddCreditAiApplication(this IServiceCollection services)
    {
        return services;
    }
}
