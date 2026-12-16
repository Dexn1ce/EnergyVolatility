# Changelog

All notable changes to EnergyVolatility will be documented
in this file.

## [Unreleased]

### Planned

- Market-derived implied volatility observations API
- Interactive 3D implied volatility scatter plots
- Automatic fallback for insufficient surface coverage

## [1.0.0]

### Added

- Layered C# and .NET solution architecture
- PostgreSQL database persistence
- Entity Framework Core migrations
- Options market data ingestion
- Treasury yield curve ingestion
- Market data preprocessing and quote filtering
- Risk-free rate interpolation
- Black-Scholes option pricing
- Analytical Greeks
- QLNet pricing benchmarks
- European option price validation
- Bisection implied volatility solver
- Implied volatility persistence
- BlackVarianceCurve construction
- BlackVarianceSurface construction
- Dense volatility surface interpolation
- Total variance diagnostics
- Interactive Plotly.js dashboard
- Expiration-specific volatility smiles
- Unit and integration test projects
- Docker development environment
- Project architecture and methodology documentation

### Known Limitations

- Standard surface construction currently succeeds
  for XOM and VLO in the initial market collection.
- Five equities have insufficient surface coverage.
- Arbitrage-free calibration is not enforced.
- Historical volatility surface persistence is not implemented.
