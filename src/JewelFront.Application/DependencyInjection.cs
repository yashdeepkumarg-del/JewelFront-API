using JewelFront.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JewelFront.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddJewelApplication(this IServiceCollection services)
    {
        services.AddSingleton<IJewelPricingCalculator, JewelPricingCalculator>();
        services.AddSingleton<IRfidAuditReconciler, RfidAuditReconciler>();
        return services;
    }
}
