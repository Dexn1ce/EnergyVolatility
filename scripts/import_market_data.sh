#!/usr/bin/env bash

set -euo pipefail

source "$(dirname "${BASH_SOURCE[0]}")/config.sh"

cd "$PROJECT_ROOT"

if [[ $# -ne 2 ]]; then
    echo "Usage:"
    echo "  bash scripts/import_market_data.sh <options.csv> <rates.csv>"
    exit 1
fi

OPTIONS_FILE="$1"
RATES_FILE="$2"

if [[ ! -f "$OPTIONS_FILE" ]]; then
    echo "Options data file not found: $OPTIONS_FILE"
    exit 1
fi

if [[ ! -f "$RATES_FILE" ]]; then
    echo "Rates data file not found: $RATES_FILE"
    exit 1
fi

OPTIONS_FILE="$(realpath "$OPTIONS_FILE")"
RATES_FILE="$(realpath "$RATES_FILE")"

bash scripts/init_database.sh

dotnet restore EnergyVolatility.sln \
    --configfile NuGet.Offline.Config \
    -p:NuGetAudit=false

dotnet build EnergyVolatility.sln \
    --no-restore

echo "Importing market data..."

dotnet run \
    --project src/EnergyVolatility.API \
    --no-build \
    --no-restore \
    --no-launch-profile \
    -- --import-data \
    "$OPTIONS_FILE" \
    "$RATES_FILE"

echo "Market data import complete."
