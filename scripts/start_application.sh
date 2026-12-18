#!/usr/bin/env bash

set -euo pipefail

source "$(dirname "${BASH_SOURCE[0]}")/config.sh"

cd "$PROJECT_ROOT"

bash scripts/init_database.sh

echo "Restoring solution..."

dotnet restore EnergyVolatility.sln \
    --configfile NuGet.Offline.Config \
    -p:NuGetAudit=false

echo "Building solution..."

dotnet build EnergyVolatility.sln \
    --no-restore \
    -p:EnableSourceControlManagerQueries=false

echo "Applying database migrations..."

dotnet run \
    --project src/EnergyVolatility.API \
    --no-build \
    --no-restore \
    --no-launch-profile \
    -- --migrate

echo "Starting EnergyVolatility API..."

exec dotnet run \
    --project src/EnergyVolatility.API \
    --no-build \
    --no-restore \
    --no-launch-profile \
    --urls "$APP_URL"
