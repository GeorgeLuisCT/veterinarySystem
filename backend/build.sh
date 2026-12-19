#!/usr/bin/env bash
# Compila/prueba el backend con el SDK de .NET 10 en Docker (no hace falta tenerlo instalado).
#   ./build.sh                         → dotnet build
#   ./build.sh test                    → dotnet test (PostgreSQL real con Testcontainers: necesita el socket de Docker)
#   ./build.sh ef migrations add X ... → cualquier otro comando de dotnet
# Los archivos que crea el contenedor quedan del usuario actual (chown al salir).
set -uo pipefail
cd "$(dirname "$0")"
docker volume create vet_nuget >/dev/null
docker run --rm --network host \
  -e DOTNET_NOLOGO=1 -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e NUGET_PACKAGES=/nuget \
  -e TESTCONTAINERS_RYUK_DISABLED=true \
  -v vet_nuget:/nuget \
  -v /var/run/docker.sock:/var/run/docker.sock \
  -v "$PWD:/app" -w /app \
  mcr.microsoft.com/dotnet/sdk:10.0 bash -c "export PATH=\$PATH:/root/.dotnet/tools; dotnet ${*:-build}; status=\$?; chown -R $(id -u):$(id -g) /app; exit \$status"
