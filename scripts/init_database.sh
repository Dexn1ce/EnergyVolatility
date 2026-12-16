#!/usr/bin/env bash

set -euo pipefail

source "$(dirname "${BASH_SOURCE[0]}")/config.sh"

if ! pg_isready -h "$DB_HOST" -p "$DB_PORT" >/dev/null; then
    pg_ctlcluster 15 main start
fi

pg_isready -h "$DB_HOST" -p "$DB_PORT"

# Create the application role only if it does not exist.
runuser -u postgres -- psql \
    -v ON_ERROR_STOP=1 \
    -v db_user="$DB_USER" \
    -v db_password="$DB_PASSWORD" <<'SQL'

SELECT format(
    'CREATE ROLE %I LOGIN PASSWORD %L',
    :'db_user',
    :'db_password'
)
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_roles
    WHERE rolname = :'db_user'
)
\gexec

SQL

# Create application and integration test databases.
for database in "$DB_NAME" "$DB_TEST_NAME"
do
    runuser -u postgres -- psql \
        -v ON_ERROR_STOP=1 \
        -v db_name="$database" \
        -v db_user="$DB_USER" <<'SQL'

SELECT format(
    'CREATE DATABASE %I OWNER %I',
    :'db_name',
    :'db_user'
)
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_database
    WHERE datname = :'db_name'
)
\gexec

SQL
done

echo "PostgreSQL initialization complete."
