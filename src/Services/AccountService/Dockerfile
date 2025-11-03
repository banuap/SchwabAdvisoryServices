FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 9090

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/Services/AccountService/SchwabAdvisory.AccountService/SchwabAdvisory.AccountService.csproj", "src/Services/AccountService/SchwabAdvisory.AccountService/"]
COPY ["src/Shared/SchwabAdvisory.Shared.Infrastructure/SchwabAdvisory.Shared.Infrastructure.csproj", "src/Shared/SchwabAdvisory.Shared.Infrastructure/"]
RUN dotnet restore "src/Services/AccountService/SchwabAdvisory.AccountService/SchwabAdvisory.AccountService.csproj"
COPY . .
WORKDIR "/src/src/Services/AccountService/SchwabAdvisory.AccountService"
RUN dotnet build "SchwabAdvisory.AccountService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SchwabAdvisory.AccountService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SchwabAdvisory.AccountService.dll"]