const tickerInput = document.getElementById("ticker");
const collectionInput = document.getElementById("collection");
const expirationInput = document.getElementById("expiration");
const loadButton = document.getElementById("loadSurface");
const statusElement = document.getElementById("status");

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

async function loadSurface() {

    const ticker = tickerInput.value;
    const collection = collectionInput.value.trim();

    clearDashboard();

    statusElement.className = "";

    statusElement.textContent =
        `Loading ${ticker} volatility surface...`;

    loadButton.disabled = true;
    tickerInput.disabled = true;
    collectionInput.disabled = true;

    try {

        if (typeof Plotly === "undefined") {
            throw new Error("Plotly.js is unavailable.");
        }

        if (!collection) {
            throw new Error("Enter a market collection ID.");
        }

        const url =
            "/api/volatility-surface/" +
            encodeURIComponent(collection) + "/" +
            encodeURIComponent(ticker);

        const response = await fetch(url);

        const data = await response.json();

        if (!response.ok) {
            throw new Error(
                data.error || `HTTP ${response.status}`
            );
        }

        currentSurface = data;

        await renderSurface(data);

        updateStatistics(data);

        populateExpirations(data);

        await renderSmile();

        statusElement.textContent =
            `${ticker} | Surface loaded | ` +
            `${data.densePointCount.toLocaleString()} points`;

    } catch (error) {

        clearDashboard();

        statusElement.className = "error";

        statusElement.textContent =
            `${ticker}: ${error.message}`;

    } finally {

        loadButton.disabled = false;
        tickerInput.disabled = false;
        collectionInput.disabled = false;
    }
}

loadButton.addEventListener("click", loadSurface);

tickerInput.addEventListener("change", loadSurface);

expirationInput.addEventListener("change", () => {
    renderSmile().catch(error => {
        statusElement.className = "error";
        statusElement.textContent = error.message;
    });
});

loadSurface();
