# Quantitative Methodology

## 1. Market Data Preprocessing

Option prices are estimated using the bid-ask midpoint:

$$
V_{\text{market}} = \frac{V_{\text{bid}}+V_{\text{ask}}}{2}
$$

Relative bid-ask spread:

$$
s_{\text{relative}} =
\frac{V_{\text{ask}}-V_{\text{bid}}}
{V_{\text{market}}}
$$

The standard preprocessing preset limits the relative spread
to 30%, subject to additional quote and maturity validation.

## 2. Time to Maturity

The pricing implementation uses the Actual/365 Fixed convention:

$$
T = \frac{\text{elapsed calendar days}}{365}
$$

Option expiration is modeled using the applicable Eastern
Time expiration convention.

Surface construction uses date-based Actual/365 Fixed maturities.

## 3. Risk-Free Interest Rates

Risk-free rates are obtained by interpolating Treasury yield
curve observations across maturity.

For adjacent maturity nodes:

$$
r(T)=r_1+
\frac{T-T_1}{T_2-T_1}(r_2-r_1)
$$

The current implementation treats Treasury par yields as
approximations for continuously compounded zero rates.

This is a modeling approximation rather than a fully
bootstrapped discount curve.

## 4. Forward Price and Moneyness

The theoretical forward price is:

$$
F(T)=S_0e^{(r-q)T}
$$

Spot moneyness:

$$
m_S=\frac{K}{S_0}
$$

Forward moneyness:

$$
m_F=\frac{K}{F(T)}
$$

Log-forward moneyness:

$$
k=\log\left(\frac{K}{F(T)}\right)
$$

## 5. Black-Scholes Pricing

European call and put prices are calculated as:

$$
C=S_0e^{-qT}N(d_1)-Ke^{-rT}N(d_2)
$$

$$
P=Ke^{-rT}N(-d_2)-S_0e^{-qT}N(-d_1)
$$

where:

$$
d_1=
\frac{\log(S_0/K)+(r-q+\sigma^2/2)T}
{\sigma\sqrt{T}}
$$

$$
d_2=d_1-\sigma\sqrt{T}
$$

## 6. European Option Price Bounds

Call price bounds:

$$
\max(S_0e^{-qT}-Ke^{-rT},0)
\leq C \leq S_0e^{-qT}
$$

Put price bounds:

$$
\max(Ke^{-rT}-S_0e^{-qT},0)
\leq P \leq Ke^{-rT}
$$

Quotes outside the admissible pricing interval are rejected
before implied volatility calculation.

The bid-ask interval is also examined to determine whether
it contains a feasible model price.

## 7. Implied Volatility

Implied volatility is obtained by solving:

$$
f(\sigma)=V_{\text{BS}}(\sigma)-V_{\text{market}}=0
$$

The current solver uses bracket expansion followed by
bisection.

Convergence is assessed using both option price error
and volatility bracket width.

Diagnostic information includes:

- Solver status
- Iteration count
- Function evaluations
- Bracket expansions
- Model option price
- Pricing error
- Failure reason

## 8. BlackVarianceCurve

The variance curve represents the term structure of
approximately at-the-money implied volatility.

The nearest available strike in log-forward moneyness
is selected for each maturity.

Total variance is defined as:

$$
w(T)=\sigma^2(T)T
$$

QLNet's BlackVarianceCurve interpolates total variance
between maturity nodes.

The selected observations are not necessarily at
identical forward moneyness across maturities.

## 9. BlackVarianceSurface

The volatility surface represents implied volatility
as a function of strike and maturity:

$$
\sigma=\sigma(K,T)
$$

Total variance is:

$$
w(K,T)=\sigma^2(K,T)T
$$

The surface construction pipeline:

1. Retrieve converged implied volatility observations.
2. Group observations by expiration.
3. Prefer out-of-the-money observations at duplicate strikes.
4. Validate strike and maturity coverage.
5. Determine the common strike interval.
6. Construct a rectangular total variance grid.
7. Build the QLNet BlackVarianceSurface.
8. Evaluate the surface on a dense strike-maturity grid.

The standard surface construction requires at least
five distinct strikes per maturity and sufficient
coverage around the underlying spot price.

The maximum relative gap between the nearest bracketing
strikes is 10% of spot.

At least two eligible maturities are required.

## 10. Bilinear Total Variance Interpolation

For normalized coordinates alpha and beta:

$$
\alpha=\frac{K-K_1}{K_2-K_1}
$$

$$
\beta=\frac{T-T_1}{T_2-T_1}
$$

The interpolated total variance is:

$$
w(K,T)=
(1-\alpha)(1-\beta)w_{11}
+\alpha(1-\beta)w_{21}
+(1-\alpha)\beta w_{12}
+\alpha\beta w_{22}
$$

Implied volatility is recovered using:

$$
\sigma(K,T)=\sqrt{\frac{w(K,T)}{T}}
$$

The initial implementation evaluates 50 strike nodes
and 100 maturity nodes, producing 5,000 interpolated points.

Extrapolation beyond the selected surface domain is disabled.

## 11. Total Variance Diagnostics

The implementation checks for decreasing total variance
between adjacent maturity nodes at fixed strikes.

Such intervals are reported as diagnostic warnings.

They do not independently establish executable arbitrage,
particularly when forwards, dividends and market quote
timestamps differ.

The current implementation does not enforce complete
calendar or butterfly arbitrage constraints.

## 12. Model Limitations

- American equity options are approximated using European pricing.
- Dividend yields default to zero unless configured.
- Treasury par yields approximate zero rates.
- Quotes may be stale or asynchronous.
- Sparse strike coverage can prevent surface construction.
- Interpolation does not guarantee arbitrage-free option prices.

## 13. Future Research

- Market-derived implied volatility scatter plots
- SVI parameter estimation
- Bid-ask constrained calibration
- Butterfly arbitrage diagnostics
- Calendar arbitrage diagnostics
- Arbitrage-constrained volatility surface construction
- Historical surface dynamics

