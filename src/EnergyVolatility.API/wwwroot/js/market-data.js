"use strict";
const tickerInput = document.getElementById("ticker");
const collectionInput = document.getElementById("collection");
const statusElement = document.getElementById("status");
const loadButton = document.getElementById("refreshMarket");
const filters = ["expirationFilter", "typeFilter", "contractSearch", "validOnly"].map(id => document.getElementById(id));
let rawQuotes = [];
let visibleQuotes = [];
let pageNumber = 1;
const pageSize = 50;
const plotConfig = {responsive: true, displaylogo: false};
const plotLayout = {
    paper_bgcolor: "#131d2c", plot_bgcolor: "#131d2c",
    font: {color: "#e2e8f0", size: 11}, margin: {l: 65, r: 18, t: 28, b: 75},
    xaxis: {gridcolor: "#334155"}, yaxis: {gridcolor: "#334155"}
};
const num = x => Number.isFinite(Number(x)) && x !== null ? Number(x) : null;
const fmt = (x, digits = 2) => num(x) === null ? "—" : Number(x).toLocaleString(undefined, {minimumFractionDigits: digits, maximumFractionDigits: digits});
const integer = x => num(x) === null ? "—" : Number(x).toLocaleString();
const datePart = x => String(x || "").slice(0, 10);
const validPair = q => num(q.bidPrice) !== null && num(q.askPrice) !== null && q.bidPrice >= 0 && q.askPrice >= q.bidPrice && q.askPrice > 0;
function spreadPercent(q) {
    if (!validPair(q)) return null;
    const mid = (q.bidPrice + q.askPrice) / 2;
    return mid > 0 ? 100 * (q.askPrice - q.bidPrice) / mid : null;
}
function groupByExpiration(quotes) {
    const result = new Map();
    for (const q of quotes) {
        const k = datePart(q.expirationDate);
        if (!result.has(k)) result.set(k, []);
        result.get(k).push(q);
    }
    return [...result].sort((a, b) => a[0].localeCompare(b[0]));
}
function updateFilters(quotes) {
    const control = document.getElementById("expirationFilter");
    const dates = [...new Set(quotes.map(q => datePart(q.expirationDate)))].sort();
    control.replaceChildren(new Option("All expirations", ""));
    dates.forEach(date => control.add(new Option(date, date)));
    document.getElementById("typeFilter").value = "";
    document.getElementById("contractSearch").value = "";
    document.getElementById("validOnly").value = "";
}
function applyFilters() {
    const expiry = document.getElementById("expirationFilter").value;
    const type = document.getElementById("typeFilter").value;
    const text = document.getElementById("contractSearch").value.trim().toLowerCase();
    const quality = document.getElementById("validOnly").value;
    visibleQuotes = rawQuotes.filter(q =>
        (!expiry || datePart(q.expirationDate) === expiry) &&
        (!type || String(q.optionType).toLowerCase() === type) &&
        (!text || `${q.contractSymbol} ${q.strikePrice}`.toLowerCase().includes(text)) &&
        (!quality || (quality === "valid") === validPair(q))
    );
    pageNumber = 1;
    renderTable();
}
function renderTable() {
    const body = document.getElementById("chainBody");
    body.replaceChildren();
    const pages = Math.max(1, Math.ceil(visibleQuotes.length / pageSize));
    pageNumber = Math.min(Math.max(1, pageNumber), pages);
    const start = (pageNumber - 1) * pageSize;
    for (const q of visibleQuotes.slice(start, start + pageSize)) {
        const values = [
            q.contractSymbol, datePart(q.expirationDate), q.optionType,
            fmt(q.strikePrice), fmt(q.spotPrice), fmt(q.bidPrice), fmt(q.askPrice),
            fmt(q.lastPrice), fmt(spreadPercent(q)), integer(q.volume),
            integer(q.openInterest), num(q.vendorImpliedVolatility) === null ? "—" : fmt(q.vendorImpliedVolatility * 100)
        ];
        const tr = document.createElement("tr");
        for (const value of values) {
            const td = document.createElement("td");
            td.textContent = value;
            tr.appendChild(td);
        }
        body.appendChild(tr);
    }
    document.getElementById("chainSummary").textContent = `${visibleQuotes.length.toLocaleString()} displayed / ${rawQuotes.length.toLocaleString()} raw quotes`;
    document.getElementById("pageLabel").textContent = `${pageNumber} / ${pages}`;
    document.getElementById("previousPage").disabled = pageNumber === 1;
    document.getElementById("nextPage").disabled = pageNumber === pages;
}
async function drawCharts() {
    if (typeof Plotly === "undefined") throw new Error("Plotly is unavailable.");
    const groups = groupByExpiration(rawQuotes);
    const x = groups.map(([date]) => date);
    const calls = groups.map(([, rows]) => rows.filter(q => String(q.optionType).toLowerCase() === "call").length);
    const puts = groups.map(([, rows]) => rows.filter(q => String(q.optionType).toLowerCase() === "put").length);
    await Plotly.react("expiryChart", [
        {type: "bar", name: "Calls", x, y: calls, marker: {color: "#60a5fa"}},
        {type: "bar", name: "Puts", x, y: puts, marker: {color: "#fbbf24"}}
    ], {...plotLayout, barmode: "stack", yaxis: {title: "Quotes", gridcolor: "#334155"}}, plotConfig);

    const spreads = rawQuotes.map(spreadPercent).filter(x => x !== null && Number.isFinite(x));
    await Plotly.react("spreadChart", [{type: "histogram", x: spreads, nbinsx: 35, marker: {color: "#60a5fa"}}],
        {...plotLayout, xaxis: {title: "Relative bid-ask spread (%)"}, yaxis: {title: "Quotes"}}, plotConfig);
    await Plotly.react("activityChart", [
        {type: "bar", name: "Volume", x, y: groups.map(([,rows]) => rows.reduce((s,q) => s+(num(q.volume) ?? 0),0)), marker: {color: "#60a5fa"}},
        {type: "bar", name: "Open interest", x, y: groups.map(([,rows]) => rows.reduce((s,q) => s+(num(q.openInterest) ?? 0),0)), marker: {color: "#fbbf24"}}
    ], {...plotLayout, barmode: "group", yaxis: {title: "Reported contracts"}}, plotConfig);

    const strikes = [...new Set(rawQuotes.map(q => q.strikePrice))].sort((a,b)=>a-b);
    const expiryDates = groups.map(([date]) => date);
    const buckets = new Map();
    rawQuotes.forEach(q => {
        const key = `${datePart(q.expirationDate)}|${q.strikePrice}`;
        buckets.set(key, (buckets.get(key) || 0) + 1);
    });
    const z = strikes.map(strike => expiryDates.map(date => buckets.get(`${date}|${strike}`) || 0));
    await Plotly.react("coverageChart", [{type: "heatmap", x: expiryDates, y: strikes, z,
        colorscale: "Viridis", colorbar: {title: "Quotes"}, hovertemplate: "Expiration %{x}<br>Strike $%{y}<br>Quotes %{z}<extra></extra>"}],
        {...plotLayout, margin: {l: 65, r: 12, t: 26, b: 95}, yaxis: {title: "Strike price ($)"}}, plotConfig);
}
async function drawTreasury(collection, ticker) {
    const endpoint = `/api/market-data/treasury/${encodeURIComponent(collection)}/${encodeURIComponent(ticker)}`;
    const response = await fetch(endpoint);
    if (response.status === 404) {
        document.getElementById("curveCaption").textContent = "No historical curve available";
        Plotly.purge("treasuryChart");
        return;
    }
    if (!response.ok) throw new Error(`Treasury curve: HTTP ${response.status}`);
    const curve = await response.json();
    document.getElementById("curveCaption").textContent = `${curve.curveDate} | ${curve.curveType} | ${curve.currency}`;
    await Plotly.react("treasuryChart", [{type: "scatter", mode: "lines+markers", name: "Treasury par yield",
        x: curve.points.map(p => p.tenorInYears), y: curve.points.map(p => p.interestRate * 100),
        customdata: curve.points.map(p => p.tenor), line: {color: "#60a5fa"},
        hovertemplate: "%{customdata} (%{x:.3f} years)<br>Yield %{y:.3f}%<extra></extra>"}],
        {...plotLayout, xaxis: {title: "Tenor (years)", gridcolor: "#334155"},
        yaxis: {title: "Treasury par yield (%)", gridcolor: "#334155"}}, plotConfig);
}
async function loadMarketData() {
    const ticker = tickerInput.value;
    const collection = collectionInput.value.trim();
    if (!collection) {statusElement.className = "error"; statusElement.textContent = "Enter a market collection."; return;}
    loadButton.disabled = true;
    statusElement.className = "";
    statusElement.textContent = "Loading raw market quotes...";
    try {
        const url = `/api/market-data/quotes/${encodeURIComponent(collection)}/${encodeURIComponent(ticker)}`;
        const response = await fetch(url);
        const body = await response.json();
        if (!response.ok) throw new Error(body.error || `HTTP ${response.status}`);
        rawQuotes = body.quotes;
        document.getElementById("rawCount").textContent = integer(rawQuotes.length);
        document.getElementById("expirationCount").textContent = integer(body.expirationCount);
        document.getElementById("validBidAsk").textContent = integer(rawQuotes.filter(validPair).length);
        document.getElementById("totalOI").textContent = integer(rawQuotes.reduce((s,q)=>s+(num(q.openInterest) ?? 0),0));
        updateFilters(rawQuotes);
        applyFilters();
        await drawCharts();
        // The quote explorer should remain usable if the rate-curve lookup fails.
        try { await drawTreasury(collection, ticker); }
        catch (error) {document.getElementById("curveCaption").textContent = error.message; Plotly.purge("treasuryChart");}
        statusElement.textContent = `${ticker} | ${rawQuotes.length.toLocaleString()} raw option quotes | ${body.expirationCount} expirations`;
    } catch (error) {
        rawQuotes = [];
        visibleQuotes = [];
        renderTable();
        statusElement.className = "error";
        statusElement.textContent = `${ticker}: ${error.message}`;
    } finally {
        loadButton.disabled = false;
    }
}
loadButton.addEventListener("click", loadMarketData);
tickerInput.addEventListener("change", loadMarketData);
collectionInput.addEventListener("change", loadMarketData);
filters.forEach(control => control.addEventListener(control.id === "contractSearch" ? "input" : "change", applyFilters));
document.getElementById("previousPage").addEventListener("click", () => {pageNumber--; renderTable();});
document.getElementById("nextPage").addEventListener("click", () => {pageNumber++; renderTable();});
loadMarketData();
