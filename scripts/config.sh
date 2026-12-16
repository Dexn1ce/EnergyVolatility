#!/usr/bin/env bash

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ -f "$PROJECT_ROOT/.env" ]]; then
    set -a
    source "$PROJECT_ROOT/.env"
    set +a
fi

export DB_HOST="${DB_HOST:-127.0.0.1}"
export DB_PORT="${DB_PORT:-5432}"
export DB_NAME="${DB_NAME:-energy_volatility}"
export DB_TEST_NAME="${DB_TEST_NAME:-energy_volatility_test}"
export DB_USER="${DB_USER:-quant}"

: "${DB_PASSWORD:?Set DB_PASSWORD in .env or the environment}"

export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
export APP_URL="${APP_URL:-http://0.0.0.0:5080}"

export MARKET_DATA_PATH="${MARKET_DATA_PATH:-$PROJECT_ROOT/data}"
export OPTIONS_DATA_PATH="${OPTIONS_DATA_PATH:-$MARKET_DATA_PATH/options}"
export RATES_DATA_PATH="${RATES_DATA_PATH:-$MARKET_DATA_PATH/rates}"

# Quote values for Npgsql connection strings.
connection_value() {
    local value="$1"
    value="${value//\"/\"\"}"
    printf '"%s"' "$value"
}

DB_CONNECTION="Host=$(connection_value "$DB_HOST");Port=$DB_PORT;Username=$(connection_value "$DB_USER");Password=$(connection_value "$DB_PASSWORD")"

export ConnectionStrings__DefaultConnection="${ConnectionStrings__DefaultConnection:-$DB_CONNECTION;Database=$(connection_value "$DB_NAME")}"

export TEST_DB_CONNECTION_STRING="${TEST_DB_CONNECTION_STRING:-$DB_CONNECTION;Database=$(connection_value "$DB_TEST_NAME")}"
