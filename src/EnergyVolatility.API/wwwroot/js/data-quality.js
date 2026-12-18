"use strict";
const qualityTickers = ["COP", "CVX", "MPC", "PSX", "VLO", "WMB", "XOM"];
const qualityPresets = ["strict", "standard", "exploratory"];
const tickerInput = document.getElementById("ticker");
const collectionInput = document.getElementById("collection");
const presetInput = document.getElementById("preset");
const refreshButton = document.getElementById("refreshQuality");
const statusElement = document.getElementById("status");
const colors = ["#60a5fa", "#14b8a6", "#fbbf24", "#f97316", "#a78bfa"];
const plotConfig = {responsive: true, displaylogo: false};
const baseLayout = {
    paper_bgcolor: "#131d2c", plot_bgcolor: "#131d2c",
    font: {color: "#e2e8f0", size: 12},
    margin: {l: 65, r: 25, t: 24, b: 75},
    xaxis: {gridcolor: "#334155", automargin: true},
    yaxis: {gridcolor: "#334155", automargin: true}
};
let activeRequest = 0;
const displayCount = n => Number(n ?? 0).toLocaleString();
function text(id, value) { document.getElementById(id).textContent = value; }
function percent(n) { return (Number(n ?? 0) * 100).toFixed(2) + "%"; }
function entries(summary) {
    return Object.entries(summary || {}).map(([name, count]) => ({name, count: Number(count)}))
        .sort((a, b) => b.count - a.count);
}
function plot(element, traces, more = {}) {
    return Plotly.react(element, traces, {...baseLayout, ...more}, plotConfig);
}
function cleanLabel(s) { return String(s).replace(/([a-z])([A-Z])/g, "$1 $2"); }
async function report(endpoint, collection, ticker, preset) {
    const params = new URLSearchParams({preset});
    if (ticker) params.set("ticker", ticker);
    if (endpoint === "price-validation") params.set("sampleSize", "5");
    const url = `/api/${endpoint}/${encodeURIComponent(collection)}?${params}`;
    const response = await fetch(url);
    if (!response.ok) {
        const body = await response.text();
        throw new Error(`${endpoint} returned ${response.status}: ${body.slice(0, 180)}`);
    }
    return response.json();
}
function renderSamples(pre, validation) {
    const tbody = document.getElementById("sampleBody");
    const rows = [
        ...(pre.rejectedSample || []).map(q => ({
            stage: "Preprocessing", contract: q.contractSymbol,
            expiry: q.expirationDate, strike: q.strikePrice,
            reason: q.rejectionReason
        })),
        ...(validation.invalidSample || []).map(q => ({
            stage: "Price validation", contract: q.pricingInput?.contractSymbol,
            expiry: q.pricingInput?.expirationDate, strike: q.pricingInput?.strikePrice,
            reason: q.validation?.status
        }))
    ];
    tbody.replaceChildren();
    for (const row of rows) {
        const tr = document.createElement("tr");
        [row.stage, row.contract || "—", String(row.expiry || "—").slice(0, 10),
            row.strike == null ? "—" : Number(row.strike).toFixed(2),
            cleanLabel(row.reason || "Unknown")].forEach(cell => {
                const td = document.createElement("td");
                td.textContent = cell;
                tr.appendChild(td);
            });
        tbody.appendChild(tr);
    }
    if (!rows.length) {
        const tr = document.createElement("tr");
        const td = document.createElement("td");
        td.colSpan = 5; td.textContent = "No sample rejections returned.";
        tr.appendChild(td); tbody.appendChild(tr);
    }
}
async function renderDashboard(pre, v, presetReports) {
    text("rawQuotes", displayCount(v.rawQuoteCount));
    text("preprocessedQuotes", displayCount(v.preprocessedQuoteCount));
    text("validQuotes", displayCount(v.validCount));
    text("acceptanceRate", percent(v.overallAcceptanceRate));
    text("otmQuotes", displayCount(v.validOutOfTheMoneyCount));
    text("invalidQuotes", displayCount(v.invalidCount));
    const raw = Number(v.rawQuoteCount), passed = Number(v.preprocessedQuoteCount), valid = Number(v.validCount);
    if (raw !== Number(pre.totalQuotes) || passed !== Number(pre.acceptedCount) ||
        passed !== valid + Number(v.invalidCount)) {
        throw new Error("Preprocessing and validation counts are inconsistent.");
    }
    await plot("funnelChart", [{type: "bar", orientation: "h",
        y: ["Raw quotes", "Passed preprocessing", "Price-valid"],
        x: [raw, passed, valid], marker: {color: ["#64748b", "#60a5fa", "#14b8a6"]},
        text: [raw, passed, valid].map(displayCount), textposition: "auto",
        hovertemplate: "%{y}: %{x:,}<extra></extra>"}],
        {margin: {l: 170, r: 25, t: 20, b: 50}, yaxis: {autorange: "reversed"},
         xaxis: {title: "Quotes", rangemode: "tozero", gridcolor: "#334155"}});
    const rejects = entries(pre.rejectionSummary);
    await plot("rejectionChart", [{type: "bar", orientation: "h",
        y: rejects.map(x => cleanLabel(x.name)), x: rejects.map(x => x.count),
        marker: {color: "#f97316"}, hovertemplate: "%{y}: %{x:,}<extra></extra>"}],
        {margin: {l: 185, r: 25, t: 25, b: 50}, yaxis: {autorange: "reversed", automargin: true},
         xaxis: {title: "Rejected quotes", gridcolor: "#334155"}});
    const outcomes = entries(v.validationSummary);
    await plot("validationChart", [{type: "bar", x: outcomes.map(x => cleanLabel(x.name)),
        y: outcomes.map(x => x.count), marker: {color: "#60a5fa"},
        hovertemplate: "%{x}: %{y:,}<extra></extra>"}],
        {xaxis: {tickangle: -30, automargin: true}, yaxis: {title: "Quotes", gridcolor: "#334155"}});
    const feasibility = entries(v.bidAskSummary);
    await plot("feasibilityChart", [{type: "bar", x: feasibility.map(x => cleanLabel(x.name)),
        y: feasibility.map(x => x.count), marker: {color: colors.slice(0, feasibility.length)},
        hovertemplate: "%{x}: %{y:,}<extra></extra>"}],
        {xaxis: {tickangle: -25, automargin: true}, yaxis: {title: "Quotes", gridcolor: "#334155"}});
    const groups = [...(v.maturityCoverage || [])].sort((a, b) =>
        String(a.expirationDate).localeCompare(String(b.expirationDate)));
    const x = groups.map(g => `${g.underlyingSymbol || "ALL"} ${String(g.expirationDate).slice(0, 10)}`);
    await plot("maturityChart", [
        {type: "bar", name: "Valid ITM + OTM", x, y: groups.map(g => Number(g.validCount) - Number(g.validOtmCount)), marker: {color: "#60a5fa"}},
        {type: "bar", name: "Valid OTM", x, y: groups.map(g => Number(g.validOtmCount)), marker: {color: "#14b8a6"}}
    ], {barmode: "stack", margin: {l: 55, r: 20, t: 25, b: 100},
        xaxis: {tickangle: -50, automargin: true, type: "category"},
        yaxis: {title: "Price-valid quotes", gridcolor: "#334155"},
        legend: {orientation: "h", y: 1.18}});
    const presetRows = qualityPresets.map(preset => ({
        preset, report: presetReports[preset]
    }));
    await plot("presetChart", [
        {type: "bar", name: "Passed preprocessing", x: qualityPresets,
            y: presetRows.map(x => x.report.preprocessedQuoteCount), marker: {color: "#60a5fa"}},
        {type: "bar", name: "Price-valid", x: qualityPresets,
            y: presetRows.map(x => x.report.validCount), marker: {color: "#14b8a6"}}
    ], {barmode: "group", xaxis: {title: "Preprocessing preset"},
        yaxis: {title: "Quotes", gridcolor: "#334155"}, legend: {orientation: "h", y: 1.15}});
    const tbody = document.getElementById("presetBody");
    tbody.replaceChildren();
    for (const {preset, report: r} of presetRows) {
        const tr = document.createElement("tr");
        [preset, displayCount(r.rawQuoteCount), displayCount(r.preprocessedQuoteCount),
            displayCount(r.validCount), displayCount(r.invalidCount), percent(r.overallAcceptanceRate)]
            .forEach(cell => {const td = document.createElement("td"); td.textContent = cell; tr.appendChild(td);});
        tbody.appendChild(tr);
    }
    renderSamples(pre, v);
}
async function loadQuality() {
    const collection = collectionInput.value.trim(), ticker = tickerInput.value;
    const preset = presetInput.value;
    if (!collection) {
        statusElement.className = "error";
        statusElement.textContent = "Enter a market collection.";
        return;
    }
    const requestId = ++activeRequest;
    refreshButton.disabled = true;
    statusElement.className = "";
    statusElement.textContent = "Analyzing preprocessing and price validation...";
    try {
        if (typeof Plotly === "undefined") throw new Error("Plotly library is missing.");
        const [pre, selected, ...otherReports] = await Promise.all([
            report("preprocessing", collection, ticker, preset),
            report("price-validation", collection, ticker, preset),
            ...qualityPresets.filter(p => p !== preset).map(p =>
                report("price-validation", collection, ticker, p))
        ]);
        if (requestId !== activeRequest) return;
        const presetReports = {[preset]: selected};
        qualityPresets.filter(p => p !== preset).forEach((p, i) => presetReports[p] = otherReports[i]);
        await renderDashboard(pre, selected, presetReports);
        if (requestId !== activeRequest) return;
        statusElement.textContent = `${ticker || "All equities"} | ${preset} preset | ` +
            `${displayCount(selected.validCount)} price-valid of ${displayCount(selected.rawQuoteCount)} raw quotes`;
    } catch (error) {
        if (requestId === activeRequest) {
            statusElement.className = "error";
            statusElement.textContent = error.message;
        }
    } finally {
        if (requestId === activeRequest) refreshButton.disabled = false;
    }
}
refreshButton.addEventListener("click", loadQuality);
collectionInput.addEventListener("change", loadQuality);
tickerInput.addEventListener("change", loadQuality);
presetInput.addEventListener("change", loadQuality);
loadQuality();
