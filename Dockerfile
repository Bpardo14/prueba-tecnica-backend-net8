# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY src/PruebaTecnica.Api/PruebaTecnica.Api.csproj src/PruebaTecnica.Api/

RUN dotnet restore src/PruebaTecnica.Api/PruebaTecnica.Api.csproj

COPY src/PruebaTecnica.Api/ src/PruebaTecnica.Api/

RUN dotnet publish src/PruebaTecnica.Api/PruebaTecnica.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Etapa de ejecución
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "PruebaTecnica.Api.dll"]