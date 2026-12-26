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
        var rawProvider = configuration["Database:Provider"]?.Trim();
        var databaseUrl = configuration["DATABASE_URL"] ?? Environment.GetEnvironmentVariable("DATABASE_URL");
        var rawConnection = configuration.GetConnectionString("JewelDb");

        var usePostgres =
            string.Equals(rawProvider, "PostgreSql", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(rawProvider, "Postgres", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(rawProvider, "Npgsql", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(databaseUrl) && IsPostgresUri(databaseUrl)) ||
            (!string.IsNullOrWhiteSpace(rawConnection) && (IsPostgresUri(rawConnection) || rawConnection.Contains("Host=", StringComparison.OrdinalIgnoreCase)));

        if (usePostgres)
        {
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
            var source = !string.IsNullOrWhiteSpace(databaseUrl) ? databaseUrl : rawConnection;
            if (string.IsNullOrWhiteSpace(source))
                throw new InvalidOperationException("PostgreSQL connection string ('DATABASE_URL' or 'ConnectionStrings:JewelDb') is not configured.");

            var npgsqlConn = IsPostgresUri(source) ? ConvertPostgresUriToNpgsql(source) : source;
            services.AddDbContext<JewelDbContext>(options =>
                options.UseNpgsql(npgsqlConn, npgsql =>
                    npgsql.MigrationsAssembly(typeof(JewelDbContext).Assembly.FullName)));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(rawConnection))
                throw new InvalidOperationException("Connection string 'JewelDb' is not configured.");

            services.AddDbContext<JewelDbContext>(options =>
                options.UseSqlServer(rawConnection, sql =>
                    sql.MigrationsAssembly(typeof(JewelDbContext).Assembly.FullName)));
        }

        services.AddScoped<IJewelDbContext>(sp => sp.GetRequiredService<JewelDbContext>());
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        return services;
    }

    private static bool IsPostgresUri(string value) =>
        value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    private static string ConvertPostgresUriToNpgsql(string uriString)
    {
        var uri = new Uri(uriString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var port = uri.Port > 0 ? uri.Port : 5432;
        var database = uri.AbsolutePath.TrimStart('/');

        var sslMode = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                      uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            ? "Prefer"
            : "Require";

        return $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};SSL Mode={sslMode};Trust Server Certificate=true";
    }
}
