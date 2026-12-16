
# ==========================================================
# Stage 1: Prepare local Plotly.js bundle
# ==========================================================

FROM debian:bookworm-slim@sha256:7c7b2c966bc9ee8cedfeef67e0e279108992c77681fa595db4a9d65c06ccc587 AS frontend

ARG PLOTLY_VERSION=3.0.1

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        nodejs \
        npm \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /tmp/frontend

RUN npm pack "plotly.js-dist-min@${PLOTLY_VERSION}" \
    && tar -xzf "plotly.js-dist-min-${PLOTLY_VERSION}.tgz" \
    && mkdir -p /opt/frontend/js \
    && cp package/plotly.min.js /opt/frontend/js/ \
    && test -s /opt/frontend/js/plotly.min.js


# ==========================================================
# Stage 2: System dependencies
# ==========================================================

FROM debian:bookworm-slim@sha256:7c7b2c966bc9ee8cedfeef67e0e279108992c77681fa595db4a9d65c06ccc587 AS base

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        curl \
        git \
        bash \
        postgresql-15 \
        postgresql-client-15 \
        nodejs \
    && curl -fsSL \
        https://packages.microsoft.com/config/debian/12/packages-microsoft-prod.deb \
        -o /tmp/packages-microsoft-prod.deb \
    && dpkg -i /tmp/packages-microsoft-prod.deb \
    && rm /tmp/packages-microsoft-prod.deb \
    && apt-get update \
    && apt-get install -y --no-install-recommends \
        dotnet-sdk-10.0 \
    && rm -rf /var/lib/apt/lists/*

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    DOTNET_NOLOGO=1 \
    NUGET_PACKAGES=/root/.nuget/packages

RUN mkdir -p /var/run/postgresql \
    && chown postgres:postgres /var/run/postgresql \
    && chmod 2775 /var/run/postgresql

RUN if [ ! -f /var/lib/postgresql/15/main/PG_VERSION ]; then \
        pg_createcluster 15 main; \
    fi


# ==========================================================
# Stage 3: Offline NuGet package preparation
# ==========================================================

FROM base AS packages

WORKDIR /tmp/package-cache

RUN dotnet new classlib \
        --framework net10.0 \
        --no-restore \
    && dotnet add package QLNet \
        --version 1.13.1 --no-restore \
    && dotnet add package MathNet.Numerics \
        --version 5.0.0 --no-restore \
    && dotnet add package Npgsql \
        --version 10.0.0 --no-restore \
    && dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL \
        --version 10.0.0 --no-restore \
    && dotnet add package Microsoft.EntityFrameworkCore.Design \
        --version 10.0.0 --no-restore \
    && dotnet add package CsvHelper \
        --version 33.0.1 --no-restore \
    && dotnet add package xunit \
        --version 2.9.2 --no-restore \
    && dotnet add package xunit.runner.visualstudio \
        --version 2.8.2 --no-restore \
    && dotnet add package Microsoft.NET.Test.Sdk \
        --version 17.14.1 --no-restore \
    && dotnet restore -p:NuGetAudit=false

RUN dotnet tool install dotnet-ef \
        --tool-path /opt/dotnet-tools \
        --version 10.0.0


# ==========================================================
# Stage 4: Final development environment
# ==========================================================

FROM base AS development

COPY --from=packages \
    /root/.nuget/packages/ /root/.nuget/packages/

COPY --from=packages \
    /opt/dotnet-tools/ /opt/dotnet-tools/

COPY --from=frontend \
    /opt/frontend/js/ /opt/frontend/js/

ENV PATH="/opt/dotnet-tools:${PATH}"

RUN mkdir -p /opt/market-data/options \
    /opt/market-data/rates

ENV MARKET_DATA_PATH=/opt/market-data \
    OPTIONS_DATA_PATH=/opt/market-data/options \
    RATES_DATA_PATH=/opt/market-data/rates 

WORKDIR /app

# Validate installed dependencies.

RUN dotnet --info \
    && dotnet ef --version \
    && psql --version \
    && /usr/lib/postgresql/15/bin/postgres --version \
    && node --version \
    && pg_lsclusters \
    && test -s /opt/frontend/js/plotly.min.js \
    && test -d /root/.nuget/packages/npgsql \
    && test -d /root/.nuget/packages/qlnet

EXPOSE 5080

CMD ["/bin/bash"]
