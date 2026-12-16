# Contributing to EnergyVolatility

## Development Workflow

All new functionality should be implemented in a feature branch
and submitted through a pull request.

Do not commit new features directly to main.

## Branch Naming

- feat/<feature-name>
- fix/<bug-description>
- refactor/<component-name>
- docs/<documentation-topic>
- test/<test-description>
- chore/<maintenance-task>

## Commit Messages

Use descriptive conventional commit messages.

Examples:

    feat(api): expose implied volatility observations
    feat(ui): add interactive 3D scatter plot
    fix(pricing): handle numerical precision limits
    test(pricing): validate implied volatility convergence
    docs: document total variance interpolation

## Creating a Feature Branch

    git switch main
    git pull origin main
    git switch -c feat/feature-name

## Building the Solution

    dotnet restore EnergyVolatility.sln
    dotnet build EnergyVolatility.sln --no-restore

## Running Unit Tests

    dotnet test tests/EnergyVolatility.UnitTests

Integration tests require a dedicated PostgreSQL test database.

Never execute integration tests against a production database.

## Quantitative Implementation Requirements

Changes to financial algorithms should document:

- Mathematical assumptions
- Numerical method
- Input validation
- Boundary conditions
- Numerical tolerances
- Failure handling
- Model limitations

Changes should include appropriate numerical tests.

## Pull Request Requirements

- Explain the motivation for the change.
- Describe the implementation.
- Include relevant test results.
- Document changes to API contracts.
- Include screenshots for visualization changes.
- Identify numerical or financial limitations.

## Market Data and Security

Do not commit:

- Database passwords
- API credentials
- Local environment files
- Database backups
- Downloaded proprietary market data
- Generated build artifacts

