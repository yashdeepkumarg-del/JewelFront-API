using JewelFront.Application.Interfaces;
using JewelFront.Infrastructure.Auth;
using JewelFront.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JewelFront.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddJewelInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("JewelDb")
            ?? throw new InvalidOperationException("Connection string 'JewelDb' is not configured.");

        services.AddDbContext<JewelDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(JewelDbContext).Assembly.FullName)));

        services.AddScoped<IJewelDbContext>(sp => sp.GetRequiredService<JewelDbContext>());
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        return services;
    }
}
