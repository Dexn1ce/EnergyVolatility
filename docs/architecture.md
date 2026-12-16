# Software Architecture

## Overview

EnergyVolatility follows a layered architecture separating
financial models, numerical algorithms, persistence,
application services and presentation.

## Project Responsibilities

### EnergyVolatility.Domain

Defines the financial domain entities and repository contracts.

Principal entities include:

- Underlying
- OptionContract
- OptionQuote
- MarketSnapshot
- RateCurve
- RatePoint
- ImpliedVolatility
- VolatilitySurface
- VolatilitySurfacePoint

### EnergyVolatility.Pricing

Contains quantitative pricing algorithms and financial conventions.

Responsibilities include:

- Black-Scholes option pricing
- Analytical Greeks
- European option price bounds
- Quote filtering
- Forward price calculation
- Moneyness calculation
- Interest rate interpolation
- Implied volatility root finding
- QLNet benchmark implementations

### EnergyVolatility.Infrastructure

Provides database persistence and market data ingestion.

Responsibilities include:

- Entity Framework Core database context
- PostgreSQL repositories
- CSV data import
- Database migrations
- Entity configuration

### EnergyVolatility.Calibration

Reserved for volatility smile and surface calibration algorithms.

Planned functionality includes SVI calibration and
arbitrage-constrained optimization.

### EnergyVolatility.Application

Coordinates financial computation and data access.

Principal services include:

- MarketDataPreprocessingService
- RiskFreeRateService
- MarketPriceValidationService
- ImpliedVolatilityCalculationService
- BlackVarianceCurveService
- BlackVarianceSurfaceService

### EnergyVolatility.API

Exposes application services through REST endpoints and
serves the interactive Plotly.js dashboard.

## Data Processing Pipeline

```mermaid
flowchart TD
    A[Options CSV] --> C[Market Data Import]
    B[Treasury Yield CSV] --> C
    C --> D[PostgreSQL]
    D --> E[Market Data Preprocessing]
    E --> F[Option Price Validation]
    F --> G[Implied Volatility Solver]
    G --> H[Persisted IV Observations]
    H --> I[BlackVarianceCurve]
    H --> J[BlackVarianceSurface]
    I --> K[REST API]
    J --> K
    K --> L[Plotly Dashboard]
```

## Database Relationships

```mermaid
erDiagram
    UNDERLYING ||--o{ OPTION_CONTRACT : defines
    UNDERLYING ||--o{ MARKET_SNAPSHOT : observes
    OPTION_CONTRACT ||--o{ OPTION_QUOTE : receives
    MARKET_SNAPSHOT ||--o{ OPTION_QUOTE : contains
    OPTION_QUOTE ||--o| IMPLIED_VOLATILITY : produces
    RATE_CURVE ||--o{ RATE_POINT : contains
    UNDERLYING ||--o{ VOLATILITY_SURFACE : identifies
    VOLATILITY_SURFACE ||--o{ VOLATILITY_SURFACE_POINT : contains
```

## Surface Construction

The current implementation constructs volatility surfaces
on demand using persisted implied volatility observations.

The surface persistence entities are available in the domain
model, but historical surface persistence is not yet implemented.

## Design Principles

- Separate numerical pricing from database access.
- Keep financial algorithms independently testable.
- Validate market data before numerical computation.
- Preserve numerical diagnostics and failure reasons.
- Avoid unsupported volatility extrapolation.
- Distinguish market-derived observations from interpolated values.

