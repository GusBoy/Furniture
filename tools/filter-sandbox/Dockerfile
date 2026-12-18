# syntax=docker/dockerfile:1
# The stub BigCommerce REST API and stub WebDAV (FilterSandbox) as a container, for run-docker.sh. Test data only.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN --mount=type=secret,id=ca,required=false \
    if [ -f /run/secrets/ca ]; then cp /run/secrets/ca /usr/local/share/ca-certificates/build-proxy.crt && update-ca-certificates; fi
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /src
COPY . .
RUN dotnet publish tools/filter-sandbox/FilterSandbox/FilterSandbox.csproj -c Release -o /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "FilterSandbox.dll"]
CMD ["/out"]
