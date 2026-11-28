# =============================================
# DOCKERFILE — glam-api (.NET 10)
# Multi-stage: build separado del runtime.
# La imagen final NO incluye el SDK (.NET SDK ~750MB → runtime ~220MB).
# =============================================

# ── Stage 1: Build ────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar solo los archivos .csproj primero.
# Docker cachea esta capa: si no cambia ningún .csproj,
# el restore de NuGet no se vuelve a ejecutar en rebuilds.
COPY ["Glam.API/Glam.API.csproj",                     "Glam.API/"]
COPY ["Glam.Services/Glam.Services.csproj",            "Glam.Services/"]
COPY ["Glam.Data/Glam.Data.csproj",                    "Glam.Data/"]
COPY ["Glam.Security/Glam.Security.csproj",            "Glam.Security/"]
COPY ["Glam.ExternalServices/Glam.ExternalServices.csproj", "Glam.ExternalServices/"]

RUN dotnet restore "Glam.API/Glam.API.csproj"

# Copiar el resto del código fuente y publicar en Release
COPY . .
WORKDIR "/src/Glam.API"
RUN dotnet publish "Glam.API.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ── Stage 2: Runtime ──────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

# Crear el directorio para imágenes de productos subidas.
# En producción se monta como volumen Docker para persistencia.
RUN mkdir -p /app/wwwroot/imagenes/productos

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Glam.API.dll"]
