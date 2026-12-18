# ============ Stage 1: build ============
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first so the restore layer is cached
COPY src/ShoeHub.Web/ShoeHub.Web.csproj src/ShoeHub.Web/
RUN dotnet restore src/ShoeHub.Web/ShoeHub.Web.csproj

# Copy the rest of the source and publish
COPY src/ src/
RUN dotnet publish src/ShoeHub.Web/ShoeHub.Web.csproj -c Release -o /app/publish --no-restore

# ============ Stage 2: runtime ============
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Folders for uploaded product images and data-protection keys (mounted as volumes)
RUN mkdir -p /data/uploads /data/keys && chown -R $APP_UID:$APP_UID /data

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    Storage__UploadsPath=/data/uploads \
    Storage__KeysPath=/data/keys

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ShoeHub.Web.dll"]
