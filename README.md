# JewelFront API (.NET 8 + SignalR + SQL Server 2022)

Clean Architecture backend powering the **JewelFront** Jewellery ERP, Counter POS, RFID Audit Suite, and Android Handheld Companion.

## Local Development

```powershell
dotnet test JewelFront.sln
dotnet run --project src/JewelFront.Api
```

- API / Swagger (Development): `http://localhost:5112/swagger`
- Health check: `GET /api/v1/health`
- SignalR hub: `/hubs/rfid` (JWT via `access_token` query string)

## Required Production Environment Variables

Never commit real secrets. Configure these on your host (IIS / Docker / Railway / Render / Azure):

| Variable | Example / Notes |
| :--- | :--- |
| `DATABASE_URL` | **Render PostgreSQL** Internal/External URL (`postgresql://...`) — auto-detected! |
| `ConnectionStrings__JewelDb` | Optional alternative for SQL Server 2022 or standard Npgsql connection string |
| `Database__Provider` | Optional override: `PostgreSql` or `SqlServer` (auto-detected from URL/conn string) |
| `Jwt__SigningKey` | Strong random secret (≥ 32 bytes) |
| `Jwt__Issuer` | `JewelFront.Api` (optional override) |
| `Jwt__Audience` | `JewelFront.Clients` (optional override) |
| `Cors__AllowedOrigins__0` | Your live frontend origin (e.g. `https://jewelfront.vercel.app`) |
| `Database__SeedOnStartup` | `true` on first launch to auto-create tables & seed roles/sample data, then `false` |

## Docker Build & Run

```bash
docker build -t jewelfront-api .
docker run -p 8080:8080 \
  -e ConnectionStrings__JewelDb="Server=...;Database=JewelDB;User Id=...;Password=...;TrustServerCertificate=True" \
  -e Jwt__SigningKey="your-strong-32-plus-char-secret" \
  -e Cors__AllowedOrigins__0="https://your-frontend.vercel.app" \
  jewelfront-api
```

## Windows IIS Deployment

1. Install **ASP.NET Core 8.0 Hosting Bundle** and **SQL Server 2022 Express**.
2. Publish: `dotnet publish src/JewelFront.Api -c Release -o C:\inetpub\jewelfront-api`
3. Enable **WebSockets Protocol** in IIS (required for SignalR `/hubs/rfid`).
4. Set the environment variables above in IIS / `web.config` and bind HTTPS via `win-acme`.
