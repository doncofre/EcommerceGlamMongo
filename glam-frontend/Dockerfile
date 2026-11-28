# =============================================
# DOCKERFILE — glam-frontend (React + Vite)
# Multi-stage: Node para compilar, nginx para servir.
# La imagen final solo tiene los archivos estáticos (~50MB).
# =============================================

# ── Stage 1: Build ────────────────────────────────────────
FROM node:20-alpine AS build
WORKDIR /app

# Copiar package files primero para cachear la instalación de dependencias.
# Si no cambia package.json, npm ci no se vuelve a ejecutar en rebuilds.
COPY package*.json ./
RUN npm ci

# Copiar el código y compilar con Vite.
# VITE_API_URL no está seteado → Vite usa el fallback '/api' del axiosConfig.
# El nginx reverse proxy se encarga de rutear /api/ al contenedor de la API.
COPY . .
RUN npm run build

# ── Stage 2: Servir con nginx ─────────────────────────────
FROM nginx:alpine AS final

# Copiar los archivos compilados
COPY --from=build /app/dist /usr/share/nginx/html

# Copiar la configuración de nginx para React SPA
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
