FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 9091

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/Services/PortfolioService/SchwabAdvisory.PortfolioService/SchwabAdvisory.PortfolioService.csproj", "src/Services/PortfolioService/SchwabAdvisory.PortfolioService/"]
COPY ["src/Shared/SchwabAdvisory.Shared.Infrastructure/SchwabAdvisory.Shared.Infrastructure.csproj", "src/Shared/SchwabAdvisory.Shared.Infrastructure/"]
RUN dotnet restore "src/Services/PortfolioService/SchwabAdvisory.PortfolioService/SchwabAdvisory.PortfolioService.csproj"
COPY . .
WORKDIR "/src/src/Services/PortfolioService/SchwabAdvisory.PortfolioService"
RUN dotnet build "SchwabAdvisory.PortfolioService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SchwabAdvisory.PortfolioService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SchwabAdvisory.PortfolioService.dll"]