FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 9092

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/WebApp/SchwabAdvisory.WebApp/SchwabAdvisory.WebApp.csproj", "src/WebApp/SchwabAdvisory.WebApp/"]
COPY ["src/Shared/SchwabAdvisory.Shared.Infrastructure/SchwabAdvisory.Shared.Infrastructure.csproj", "src/Shared/SchwabAdvisory.Shared.Infrastructure/"]
RUN dotnet restore "src/WebApp/SchwabAdvisory.WebApp/SchwabAdvisory.WebApp.csproj"
COPY . .
WORKDIR "/src/src/WebApp/SchwabAdvisory.WebApp"
RUN dotnet build "SchwabAdvisory.WebApp.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SchwabAdvisory.WebApp.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SchwabAdvisory.WebApp.dll"]