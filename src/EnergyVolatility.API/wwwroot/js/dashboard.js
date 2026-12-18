const tickerInput = document.getElementById("ticker");
const collectionInput = document.getElementById("collection");
const expirationInput = document.getElementById("expiration");
const loadButton = document.getElementById("loadSurface");
const statusElement = document.getElementById("status");
const visualizationModeInput = document.getElementById("visualizationMode");

let currentSurface = null;

const chartConfig = {
    responsive: true,
    displaylogo: false,
    scrollZoom: true
};

const axisStyle = {
    color: "#cbd5e1",
    gridcolor: "#334155",
    backgroundcolor: "#101827",
    showbackground: true
};

function setText(id, value) {
    document.getElementById(id).textContent = value;
}

function percentage(value) {
    return (value * 100).toFixed(2) + "%";
}

function clearDashboard() {

    currentSurface = null;

    const fields = [
        "spotPrice",
        "availableQuotes",
        "maturityCount",
        "pointCount",
        "minimumIV",
        "maximumIV",
        "referenceDate",
        "interpolationMethod",
        "strikeRange",
        "matrixNodes",
        "interpolatedNodes",
        "varianceDiagnostics"
    ];

    fields.forEach(id => setText(id, "—"));

    expirationInput.replaceChildren();
    expirationInput.disabled = true;

    document.getElementById("varianceDiagnostics")
        .classList.remove("warning");

    if (typeof Plotly !== "undefined") {
        Plotly.purge("surfaceChart");
        Plotly.purge("smileChart");
    }
}

function buildSurfaceMatrices(data) {

    const rows = data.denseStrikeCount;
    const columns = data.denseMaturityCount;
    const points = data.densePoints;

    if (!Array.isArray(points) ||
        points.length !== rows * columns) {

        throw new Error("Invalid surface dimensions.");
    }

    const x = [];
    const y = [];
    const z = [];
    const customData = [];

    for (let i = 0; i < rows; i++) {

        const xRow = [];
        const yRow = [];
        const zRow = [];
        const metadataRow = [];

        for (let j = 0; j < columns; j++) {

            const point = points[i * columns + j];

            xRow.push(point.timeToMaturity * 365);

            yRow.push(point.impliedVolatility * 100);

            zRow.push(point.moneyness);

            metadataRow.push([
                point.expirationDate.substring(0, 10),
                point.strikePrice,
                point.timeToMaturity,
                point.totalVariance
            ]);
        }

        x.push(xRow);
        y.push(yRow);
        z.push(zRow);
        customData.push(metadataRow);
    }

    return { x, y, z, customData };
}

async function renderSurface(data) {

    const matrices = buildSurfaceMatrices(data);

    const firstRow = data.densePoints.slice(
        0, data.denseMaturityCount
    );

    const tickValues = [];
    const tickLabels = [];

    for (let i = 0; i <= 5; i++) {

        const index = Math.round(
            i * (firstRow.length - 1) / 5
        );

        const point = firstRow[index];

        tickValues.push(point.timeToMaturity * 365);

        tickLabels.push(
            point.expirationDate.substring(0, 10)
        );
    }

    const trace = {
        type: "surface",

        x: matrices.x,
        y: matrices.y,
        z: matrices.z,

        surfacecolor: matrices.y,

        colorscale: "Viridis",

        customdata: matrices.customData,

        colorbar: {
            title: {
                text: "IV (%)"
            }
        },

        hovertemplate:
            "Expiration: %{customdata[0]}<br>" +
            "IV: %{y:.2f}%<br>" +
            "Moneyness: %{z:.4f}<br>" +
            "Strike: $%{customdata[1]:.2f}<br>" +
            "Maturity: %{customdata[2]:.4f} years<br>" +
            "Total variance: %{customdata[3]:.6f}" +
            "<extra></extra>"
    };

    const layout = {

        title: {
            text: `${data.ticker} Volatility Surface`
        },

        paper_bgcolor: "#131d2c",
        plot_bgcolor: "#131d2c",

        font: {
            color: "#e2e8f0"
        },

        autosize: true,

        margin: {
            l: 10,
            r: 10,
            b: 10,
            t: 50
        },

        scene: {

            xaxis: {
                ...axisStyle,
                title: { text: "Expiration" },
                tickmode: "array",
                tickvals: tickValues,
                ticktext: tickLabels
            },

            yaxis: {
                ...axisStyle,
                title: { text: "Implied Volatility (%)" }
            },

            zaxis: {
                ...axisStyle,
                title: { text: "Moneyness (K/S)" },
                tickformat: ".3f"
            },

            aspectmode: "cube",

            camera: {
                eye: {
                    x: 1.5,
                    y: 1.6,
                    z: 1.2
                }
            }
        }
    };

    await Plotly.react(
        "surfaceChart",
        [trace],
        layout,
        chartConfig
    );
}

function populateExpirations(data) {

    expirationInput.replaceChildren();

    for (const date of data.expirationDates) {

        const option = document.createElement("option");

        option.value = date;
        option.textContent = date;

        expirationInput.appendChild(option);
    }

    expirationInput.disabled = false;
}

async function renderSmile() {

    if (!currentSurface) {
        return;
    }

    const expiration = expirationInput.value;

    const points = currentSurface.points
        .filter(p => p.expirationDate === expiration)
        .sort((a, b) => a.strikePrice - b.strikePrice);

    const trace = {

        type: "scatter",
        mode: "lines+markers",

        x: points.map(p => p.strikePrice),

        y: points.map(
            p => p.impliedVolatility * 100
        ),

        customdata: points.map(p => [
            p.moneyness,
            p.totalVariance
        ]),

        line: {
            color: "#60a5fa",
            width: 2
        },

        marker: {
            size: 7
        },

        hovertemplate:
            "Strike: $%{x:.2f}<br>" +
            "IV: %{y:.2f}%<br>" +
            "Moneyness: %{customdata[0]:.4f}<br>" +
            "Total variance: %{customdata[1]:.6f}" +
            "<extra></extra>"
    };

    const layout = {

        title: {
            text:
                `${currentSurface.ticker} | ${expiration}`
        },

        paper_bgcolor: "#131d2c",
        plot_bgcolor: "#101827",

        font: {
            color: "#e2e8f0"
        },

        xaxis: {
            title: { text: "Strike Price ($)" },
            gridcolor: "#334155"
        },

        yaxis: {
            title: { text: "Implied Volatility (%)" },
            gridcolor: "#334155"
        },

        shapes: [{
            type: "line",

            x0: currentSurface.spotPrice,
            x1: currentSurface.spotPrice,

            y0: 0,
            y1: 1,

            yref: "paper",

            line: {
                color: "#94a3b8",
                dash: "dash",
                width: 1
            }
        }],

        margin: {
            l: 70,
            r: 30,
            b: 60,
            t: 50
        }
    };

    await Plotly.react(
        "smileChart",
        [trace],
        layout,
        chartConfig
    );
}

function updateStatistics(data) {

    const ivs = data.densePoints.map(
        p => p.impliedVolatility
    );

    setText(
        "spotPrice",
        "$" + data.spotPrice.toFixed(2)
    );

    setText("availableQuotes", data.availableQuotes);

    setText("maturityCount", data.maturityCount);

    setText(
        "pointCount",
        data.densePoints.length.toLocaleString()
    );

    setText(
        "minimumIV",
        percentage(Math.min(...ivs))
    );

    setText(
        "maximumIV",
        percentage(Math.max(...ivs))
    );

    setText("referenceDate", data.referenceDate);

    setText(
        "interpolationMethod",
        data.interpolationMethod
    );

    setText(
        "strikeRange",
        `$${data.minimumStrike.toFixed(2)} – ` +
        `$${data.maximumStrike.toFixed(2)}`
    );

    setText("matrixNodes", data.matrixNodeCount);

    setText(
        "interpolatedNodes",
        `${data.interpolatedNodeCount} / ` +
        `${data.matrixNodeCount}`
    );

    const intervalCount =
        data.strikeCount * (data.maturityCount - 1);

    setText(
        "varianceDiagnostics",
        `${data.decreasingVarianceIntervals} / ` +
        `${intervalCount}`
    );

    document.getElementById("varianceDiagnostics")
        .classList.toggle(
            "warning",
            data.decreasingVarianceIntervals > 0
        );
}

async function renderScatter(data) {

    if (!Array.isArray(data.observations) ||
        data.observations.length === 0) {

        throw new Error("No implied volatility observations.");
    }

    const traces = [];

    const optionTypes = [
        {
            type: "Call",
            color: "#60a5fa",
            symbol: "circle"
        },
        {
            type: "Put",
            color: "#fbbf24",
            symbol: "diamond"
        }
    ];

    for (const config of optionTypes) {

        const points = data.observations.filter(
            p => p.optionType.toLowerCase() ===
                 config.type.toLowerCase()
        );

        if (points.length === 0) {
            continue;
        }

        traces.push({

            type: "scatter3d",

            mode: "markers",

            name: `${config.type} (${points.length})`,

            x: points.map(
                p => p.expirationDate.substring(0, 10)
            ),

            y: points.map(
                p => p.impliedVolatility * 100
            ),

            z: points.map(
                p => p.moneyness
            ),

            marker: {
                size: 5,
                color: config.color,
                symbol: config.symbol,
                opacity: 0.85
            },

            customdata: points.map(p => [
                p.contractSymbol,
                p.optionType,
                p.strikePrice,
                p.spotPrice,
                p.bidPrice,
                p.askPrice,
                p.marketOptionPrice,
                p.modelOptionPrice,
                p.pricingError,
                p.timeToMaturity,
                p.totalVariance
            ]),

            hovertemplate:
                "Contract: %{customdata[0]}<br>" +
                "Type: %{customdata[1]}<br>" +
                "Expiration: %{x|%Y-%m-%d}<br>" +
                "IV: %{y:.2f}%<br>" +
                "Moneyness: %{z:.4f}<br>" +
                "Strike: $%{customdata[2]:.2f}<br>" +
                "Spot: $%{customdata[3]:.2f}<br>" +
                "Bid: $%{customdata[4]:.2f}<br>" +
                "Ask: $%{customdata[5]:.2f}<br>" +
                "Market price: $%{customdata[6]:.4f}<br>" +
                "Model price: $%{customdata[7]:.4f}<br>" +
                "Pricing error: %{customdata[8]:.3e}<br>" +
                "Maturity: %{customdata[9]:.4f} years<br>" +
                "Total variance: %{customdata[10]:.6f}" +
                "<extra></extra>"
        });
    }

    const layout = {

        title: {
            text: `${data.ticker} Market-Derived Implied Volatility`
        },

        paper_bgcolor: "#131d2c",

        plot_bgcolor: "#131d2c",

        font: {
            color: "#e2e8f0"
        },

        autosize: true,

        showlegend: true,

        legend: {
            orientation: "h",
            x: 0.5,
            xanchor: "center",
            y: -0.05
        },

        margin: {
            l: 10,
            r: 10,
            b: 40,
            t: 50
        },

        scene: {

            xaxis: {
                ...axisStyle,
                title: { text: "Expiration" },
                type: "date",
                tickformat: "%b %Y"
            },

            yaxis: {
                ...axisStyle,
                title: {
                    text: "Implied Volatility (%)"
                }
            },

            zaxis: {
                ...axisStyle,
                title: {
                    text: "Moneyness (K/S)"
                },
                tickformat: ".3f"
            },

            aspectmode: "cube",

            camera: {
                eye: {
                    x: 1.5,
                    y: 1.6,
                    z: 1.2
                }
            }
        }
    };

    await Plotly.react(
        "surfaceChart",
        traces,
        layout,
        chartConfig
    );
}


function updateObservationStatistics(data) {

    setText(
        "spotPrice",
        "$" + data.spotPrice.toFixed(2)
    );

    setText(
        "availableQuotes",
        data.observationCount
    );

    setText(
        "maturityCount",
        data.maturityCount
    );

    setText(
        "pointCount",
        data.observationCount.toLocaleString()
    );

    setText(
        "minimumIV",
        percentage(data.minimumImpliedVolatility)
    );

    setText(
        "maximumIV",
        percentage(data.maximumImpliedVolatility)
    );

    setText(
        "referenceDate",
        "N/A — individual snapshot timestamps"
    );

    setText(
        "interpolationMethod",
        "None"
    );

    setText(
        "strikeRange",
        `$${data.minimumStrike.toFixed(2)} – ` +
        `$${data.maximumStrike.toFixed(2)}`
    );

    setText("matrixNodes", "N/A");

    setText("interpolatedNodes", "N/A");

    setText("varianceDiagnostics", "Not evaluated");
}


function updateVisualizationLabels(mode) {

    const isScatter = mode === "scatter";

    setText(
        "visualizationTitle",
        isScatter
            ? "Market-Derived Implied Volatility"
            : "Implied Volatility Surface"
    );

    setText(
        "pointCountLabel",
        isScatter
            ? "Observation Points"
            : "Surface Points"
    );

    setText(
        "diagnosticsTitle",
        isScatter
            ? "Observation Diagnostics"
            : "Surface Diagnostics"
    );

    setText(
        "diagnosticDisclaimer",
        isScatter
            ? "Individual model-implied volatility observations. " +
              "No interpolation or arbitrage-free calibration " +
              "has been applied."
            : "Diagnostic volatility surface. " +
              "Arbitrage-free calibration has not been enforced."
    );

    document.getElementById("smileChart")
        .closest(".panel").hidden = isScatter;
}

async function loadVisualization() {

    const ticker = tickerInput.value;

    const collection = collectionInput.value.trim();

    const mode = visualizationModeInput.value;

    const isScatter = mode === "scatter";

    clearDashboard();

    updateVisualizationLabels(mode);

    statusElement.className = "";

    statusElement.textContent =
        `Loading ${ticker} ` +
        (isScatter ? "observations..." : "volatility surface...");

    loadButton.disabled = true;

    tickerInput.disabled = true;

    collectionInput.disabled = true;

    visualizationModeInput.disabled = true;

    try {

        if (typeof Plotly === "undefined") {
            throw new Error("Plotly.js is unavailable.");
        }

        if (!collection) {
            throw new Error("Enter a market collection ID.");
        }

        const endpoint = isScatter
            ? "/api/implied-volatility-observations/"
            : "/api/volatility-surface/";

        const url =
            endpoint +
            encodeURIComponent(collection) + "/" +
            encodeURIComponent(ticker);

        const response = await fetch(url);

        const data = await response.json();

        if (!response.ok) {
            throw new Error(
                data.error || `HTTP ${response.status}`
            );
        }

        if (isScatter) {

            await renderScatter(data);

            updateObservationStatistics(data);

            statusElement.textContent =
                `${ticker} | Market observations loaded | ` +
                `${data.observationCount} points | ` +
                `${data.callCount} calls | ` +
                `${data.putCount} puts`;

        } else {

            currentSurface = data;

            await renderSurface(data);

            updateStatistics(data);

            populateExpirations(data);

            await renderSmile();

            statusElement.textContent =
                `${ticker} | Surface loaded | ` +
                `${data.densePointCount.toLocaleString()} points`;
        }

    } catch (error) {

        clearDashboard();

        statusElement.className = "error";

        statusElement.textContent =
            `${ticker}: ${error.message}`;

    } finally {

        loadButton.disabled = false;

        tickerInput.disabled = false;

        collectionInput.disabled = false;

        visualizationModeInput.disabled = false;
    }
}

loadButton.addEventListener("click", loadVisualization);

tickerInput.addEventListener("change", loadVisualization);
visualizationModeInput.addEventListener("change", loadVisualization);

expirationInput.addEventListener("change", () => {
    renderSmile().catch(error => {
        statusElement.className = "error";
        statusElement.textContent = error.message;
    });
});

loadVisualization();
