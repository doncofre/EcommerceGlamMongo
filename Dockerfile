# =============================================
# DOCKERFILE — Glam completo en un solo servicio
#   1. Compila el frontend (React + Vite)
#   2. Publica la API (.NET 10)
#   3. Imagen final: la API sirve /api, /api/docs y el frontend (wwwroot)
# Es el que usa render.yaml. Front y back quedan en la misma URL (sin CORS).
# =============================================

# ── Stage 1: Frontend ─────────────────────────────────────
FROM node:20-alpine AS frontend
WORKDIR /front
COPY glam-frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY glam-frontend/ .
# Sin VITE_API_URL → el frontend llama a /api (misma URL)
RUN npm run build

# ── Stage 2: API ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY glam-api/Directory.Build.props ./
COPY glam-api/Glam.API/Glam.API.csproj                           Glam.API/
COPY glam-api/Glam.Services/Glam.Services.csproj                 Glam.Services/
COPY glam-api/Glam.Data/Glam.Data.csproj                         Glam.Data/
COPY glam-api/Glam.Security/Glam.Security.csproj                 Glam.Security/
COPY glam-api/Glam.ExternalServices/Glam.ExternalServices.csproj Glam.ExternalServices/
RUN dotnet restore Glam.API/Glam.API.csproj
COPY glam-api/ .
RUN dotnet publish Glam.API/Glam.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# ── Stage 3: Runtime ──────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=backend /app/publish .
COPY --from=frontend /front/dist ./wwwroot
RUN mkdir -p /app/wwwroot/imagenes/productos
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
# Render/Railway indican el puerto en $PORT; localmente usa 8080
ENTRYPOINT ["sh", "-c", "exec dotnet Glam.API.dll --urls http://0.0.0.0:${PORT:-8080}"]
