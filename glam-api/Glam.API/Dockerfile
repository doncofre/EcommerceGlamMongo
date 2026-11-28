# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar los archivos de proyecto y restaurar dependencias
COPY ["Glam.API/Glam.API.csproj", "Glam.API/"]
COPY ["Glam.Services/Glam.Services.csproj", "Glam.Services/"]
COPY ["Glam.Data/Glam.Data.csproj", "Glam.Data/"]
COPY ["Glam.Security/Glam.Security.csproj", "Glam.Security/"]
COPY ["Glam.ExternalServices/Glam.ExternalServices.csproj", "Glam.ExternalServices/"]
RUN dotnet restore "Glam.API/Glam.API.csproj"

# Copiar el resto del código y compilar
COPY . .
WORKDIR "/src/Glam.API"
RUN dotnet build "Glam.API.csproj" -c Release -o /app/build

# Etapa 2: Publicar
FROM build AS publish
RUN dotnet publish "Glam.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa 3: Imagen final (más liviana, sin el SDK)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

# Copiar solo los archivos publicados
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "Glam.API.dll"]
