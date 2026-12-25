FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY JewelFront.sln ./
COPY src/JewelFront.Domain/JewelFront.Domain.csproj src/JewelFront.Domain/
COPY src/JewelFront.Application/JewelFront.Application.csproj src/JewelFront.Application/
COPY src/JewelFront.Infrastructure/JewelFront.Infrastructure.csproj src/JewelFront.Infrastructure/
COPY src/JewelFront.Api/JewelFront.Api.csproj src/JewelFront.Api/
RUN dotnet restore src/JewelFront.Api/JewelFront.Api.csproj

COPY src/ src/
RUN dotnet publish src/JewelFront.Api/JewelFront.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "JewelFront.Api.dll"]
