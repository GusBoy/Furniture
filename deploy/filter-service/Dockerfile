# syntax=docker/dockerfile:1
# The .NET 10 filter-only service (Worker/FurnitureWorker.FilterHost) as a Linux container.
# Build from the repository root:  docker build -f deploy/filter-service/Dockerfile -t orange5/filter-service .
# Only the filter projects go into the build (Dockerfile.dockerignore is an allow-list); no *.config file of the repo
# goes in, so the legacy settings file is never baked into the image: it is mounted at run time (see docker-compose.yml).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
# Behind a TLS-inspecting proxy: pass HTTPS_PROXY as a build arg and the proxy's CA as the secret "ca" (optional).
RUN --mount=type=secret,id=ca,required=false \
    if [ -f /run/secrets/ca ]; then cp /run/secrets/ca /usr/local/share/ca-certificates/build-proxy.crt && update-ca-certificates; fi
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /src
COPY . .
RUN dotnet publish Worker/FurnitureWorker.FilterHost/FurnitureWorker.FilterHost.csproj -c Release -o /app \
      -p:UseAppHost=false -p:TreatWarningsAsErrors=false -p:IsTransformWebConfigDisabled=true \
 && rm -f /app/*.dll.config /app/web.config

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
# logs/ (NLog files) and data/ (local files of the legacy filter code, if a setting points there) are the only
# writable places; the service runs as the image's non-root "app" user.
RUN mkdir -p /app/logs /app/data && chown app:app /app/logs /app/data
USER app
# Kestrel listens on every interface on the port of Worker:ApiUrl (see ApiAddress); this overrides ServiceApiUrl of
# the mounted settings file so the container port is always 8080.
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    Worker__ApiUrl=http://localhost:8080/ \
    Worker__ServiceName=FurnitureFilterWorker
EXPOSE 8080
# The legacy settings file (connection string, BigCommerce folder, timers) is mounted here read-only.
VOLUME ["/app/logs"]
ENTRYPOINT ["dotnet", "FurnitureWorker.FilterHost.dll"]
