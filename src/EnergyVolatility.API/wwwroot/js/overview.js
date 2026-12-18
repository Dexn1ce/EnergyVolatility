"use strict";
const tickers = ["COP", "CVX", "MPC", "PSX", "VLO", "WMB", "XOM"];
const collectionInput = document.getElementById("collection");
const tickerInput = document.getElementById("ticker");
const refreshButton = document.getElementById("refreshOverview");
const statusElement = document.getElementById("status");

function showMetric(id, value) {
    document.getElementById(id).textContent = Number(value).toLocaleString();
}

function renderTable(rows) {
    const table = document.createElement("table");
    table.className = "overview-table";
    const headings = ["Ticker", "Observations", "Calls", "Puts", "Expirations", "Min IV", "Max IV"];
    const header = document.createElement("thead");
    const hr = document.createElement("tr");
    headings.forEach(text => {
        const th = document.createElement("th");
        th.textContent = text;
        hr.appendChild(th);
    });
    header.appendChild(hr);
    table.appendChild(header);
    const tbody = document.createElement("tbody");
    rows.forEach(row => {
        const tr = document.createElement("tr");
        const cells = [
            row.ticker, row.count, row.calls, row.puts, row.maturities,
            row.minIV === null ? "—" : (row.minIV * 100).toFixed(2) + "%",
            row.maxIV === null ? "—" : (row.maxIV * 100).toFixed(2) + "%"
        ];
        cells.forEach((value, index) => {
            const td = document.createElement("td");
            if (index === 0) {
                const a = document.createElement("a");
                const url = new URL("/index.html", location.origin);
                url.searchParams.set("collection", collectionInput.value.trim());
                url.searchParams.set("ticker", row.ticker);
                a.href = url.pathname + url.search;
                a.textContent = value;
                td.appendChild(a);
            } else {
                td.textContent = String(value);
            }
            tr.appendChild(td);
        });
        tbody.appendChild(tr);
    });
    table.appendChild(tbody);
    document.getElementById("overviewTable").replaceChildren(table);
}

async function loadOverview() {
    const collection = collectionInput.value.trim();
    if (!collection) {
        statusElement.className = "error";
        statusElement.textContent = "Enter a market collection.";
        return;
    }
    refreshButton.disabled = true;
    statusElement.className = "";
    statusElement.textContent = "Retrieving implied volatility observations...";
    try {
        const rows = await Promise.all(tickers.map(async ticker => {
            const url = `/api/implied-volatility-observations/${encodeURIComponent(collection)}/${encodeURIComponent(ticker)}`;
            const response = await fetch(url);
            // A ticker with no observations is represented as zero; other errors are surfaced.
            if (response.status === 404) {
                return {ticker, count: 0, calls: 0, puts: 0, maturities: 0, minIV: null, maxIV: null};
            }
            if (!response.ok) {
                throw new Error(`${ticker}: API returned HTTP ${response.status}`);
            }
            const data = await response.json();
            return {
                ticker,
                count: data.observationCount,
                calls: data.callCount,
                puts: data.putCount,
                maturities: data.maturityCount,
                minIV: data.minimumImpliedVolatility,
                maxIV: data.maximumImpliedVolatility
            };
        }));
        const total = field => rows.reduce((sum, row) => sum + row[field], 0);
        showMetric("underlyingCount", rows.filter(row => row.count > 0).length);
        showMetric("totalObservations", total("count"));
        showMetric("totalCalls", total("calls"));
        showMetric("totalPuts", total("puts"));
        if (typeof Plotly === "undefined") throw new Error("Plotly was not loaded.");
        await Plotly.react("overviewChart", [{
            type: "bar",
            x: rows.map(row => row.ticker),
            y: rows.map(row => row.count),
            marker: {color: rows.map(row => row.ticker === tickerInput.value ? "#fbbf24" : "#60a5fa")},
            hovertemplate: "%{x}<br>Persisted IV observations: %{y}<extra></extra>"
        }], {
            paper_bgcolor: "#131d2c", plot_bgcolor: "#131d2c",
            font: {color: "#e2e8f0"},
            margin: {l: 65, r: 20, t: 30, b: 55},
            xaxis: {title: "Energy equity"},
            yaxis: {title: "IV observations", rangemode: "tozero"}
        }, {responsive: true, displaylogo: false});
        renderTable(rows);
        statusElement.textContent = `${collection}: ${total("count").toLocaleString()} converged IV observations`;
    } catch (error) {
        statusElement.className = "error";
        statusElement.textContent = error.message;
    } finally {
        refreshButton.disabled = false;
    }
}

refreshButton.addEventListener("click", loadOverview);
collectionInput.addEventListener("change", loadOverview);
tickerInput.addEventListener("change", loadOverview);
loadOverview();
