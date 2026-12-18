"use strict";
const TICKERS = ["COP", "CVX", "MPC", "PSX", "VLO", "WMB", "XOM"];
const $ = id => document.getElementById(id);
const ticker = $("ticker"), collection = $("collection"), button = $("runDiagnostics"), status = $("status");
const chartConfig = {responsive: true, displaylogo: false};
const theme = {
    paper_bgcolor: "#131d2c", plot_bgcolor: "#131d2c", font: {color: "#e2e8f0"},
    margin: {l: 65, r: 22, t: 20, b: 75},
    xaxis: {gridcolor: "#334155"}, yaxis: {gridcolor: "#334155"}
};
let requestNumber = 0;
function dateString(x) { return String(x).slice(0, 10); }
function number(x) { return Number(x).toLocaleString(); }
function formatStrike(x) { return Number.isFinite(x) ? x.toFixed(2) : "—"; }
function labelCell(tr, value) {
    const td = document.createElement("td"); td.textContent = String(value); tr.append(td); return td;
}
function tableRows(id, rows) {
    const body = $(id); body.replaceChildren();
    for (const cells of rows) {
        const tr = document.createElement("tr");
        for (const cell of cells) labelCell(tr, cell);
        body.append(tr);
    }
}
function assess(data) {
    const observations = (data?.observations || []).filter(o =>
        Number.isFinite(Number(o.strikePrice)) && Number(o.strikePrice) > 0 &&
        Number.isFinite(Number(o.spotPrice)) && Number(o.spotPrice) > 0 &&
        Number.isFinite(Number(o.impliedVolatility)) && Number(o.impliedVolatility) > 0 &&
        Number.isFinite(Number(o.timeToMaturity)) && Number(o.timeToMaturity) > 0);
    const spot = Number(data.spotPrice);
    const dates = new Map();
    for (const o of observations) {
        const d = dateString(o.expirationDate);
        if (!dates.has(d)) dates.set(d, new Set());
        dates.get(d).add(Number(o.strikePrice));
    }
    const slices = [...dates.entries()].sort((a,b) => a[0].localeCompare(b[0])).map(([date, set]) => {
        const strikes = [...set].sort((a,b) => a-b);
        const below = strikes.filter(k => k <= spot);
        const above = strikes.filter(k => k >= spot);
        const gap = below.length && above.length ? (above[0] - below[below.length-1]) / spot : null;
        let reason = "Eligible";
        if (strikes.length < 5) reason = "Fewer than 5 distinct strikes";
        else if (gap === null) reason = "Does not bracket spot";
        else if (gap > .10 + 1e-12) reason = "Spot bracket gap exceeds 10%";
        return {date, count: strikes.length, min: strikes[0], max: strikes[strikes.length-1], gap,
                eligible: reason === "Eligible", reason};
    });
    const eligible = slices.filter(x => x.eligible);
    const lower = eligible.length ? Math.max(...eligible.map(x=>x.min)) : NaN;
    const upper = eligible.length ? Math.min(...eligible.map(x=>x.max)) : NaN;
    const overlap = eligible.length >= 2 && lower < upper;
    let summary = "Candidate available";
    if (!eligible.length || eligible.length < 2) summary = "Insufficient eligible maturities";
    else if (!overlap) summary = "No common strike overlap";
    return {observations, slices, eligible, lower, upper, overlap, summary};
}
function placeSummary(selected, surfaceError, surface) {
    $("obsCount").textContent = number(selected.observations.length);
    $("maturityCount").textContent = number(selected.slices.length);
    $("eligibleCount").textContent = number(selected.eligible.length);
    $("overlapResult").textContent = selected.overlap ?
        `${formatStrike(selected.lower)}–${formatStrike(selected.upper)}` : "None";
    $("surfaceStatus").textContent = surface ? "Built" : (surfaceError ? "Unavailable" : "Not checked");
}
async function plotCoverage(selected) {
    const labels = selected.slices.map(x=>x.date);
    await Plotly.react("coverageChart", [{type:"bar", x:labels, y:selected.slices.map(x=>x.count),
        marker:{color:selected.slices.map(x=>x.eligible?"#60a5fa":"#fbbf24")},
        hovertemplate:"Expiration: %{x}<br>Distinct strikes: %{y}<extra></extra>"}],
    {...theme, xaxis:{...theme.xaxis,title:"Expiration",tickangle:-45},
    yaxis:{...theme.yaxis,title:"Unique observed strikes",rangemode:"tozero"}},chartConfig);
    const slices = selected.eligible;
    const traces = slices.map((x, i) => ({type:"scatter",mode:"lines+markers",name:x.date,
        x:[x.min,x.max],y:[i,i],line:{color:"#60a5fa",width:6},
        marker:{size:7},text:[x.date,x.date],hovertemplate:"%{text}<br>Strike %{x:.2f}<extra></extra>"}));
    if (selected.overlap) traces.push({type:"scatter",mode:"lines",name:"Common interval",
        x:[selected.lower,selected.upper],y:[-.7,-.7],line:{color:"#34d399",width:8},
        hovertemplate:"Common strike %{x:.2f}<extra></extra>"});
    await Plotly.react("rangesChart", traces,
        {...theme,xaxis:{...theme.xaxis,title:"Strike price"},
        yaxis:{...theme.yaxis,title:"Eligible expiration index",tickvals:slices.map((_,i)=>i),
               ticktext:slices.map(x=>x.date)}},chartConfig);
}
async function plotVariance(surface, error) {
    if (!surface) {
        Plotly.purge("varianceChart");
        $("varianceChart").textContent = "No QLNet surface returned for this ticker.";
        $("varianceDetail").textContent = error || "The currently selected data does not support construction of the surface.";
        return;
    }
    const points = Array.isArray(surface.points) ? surface.points : [];
    const strikes = [...new Set(points.map(p=>Number(p.strikePrice)))].sort((a,b)=>a-b);
    const traces = strikes.map((strike,i) => {
        const rows = points.filter(p=>Number(p.strikePrice)===strike).sort((a,b)=>a.timeToMaturity-b.timeToMaturity);
        return {type:"scatter",mode:"lines+markers",name:`K=${strike.toFixed(2)}`,
            x:rows.map(p=>p.timeToMaturity),y:rows.map(p=>p.totalVariance),
            line:{color:["#60a5fa","#34d399","#fbbf24","#f472b6","#a78bfa","#22d3ee","#fb923c","#c084fc"][i%8]},
            hovertemplate:"T=%{x:.3f} years<br>Total variance=%{y:.4f}<extra></extra>"};
    });
    await Plotly.react("varianceChart",traces,{...theme,
        xaxis:{...theme.xaxis,title:"Time to maturity (years)"},
        yaxis:{...theme.yaxis,title:"Total variance (σ²T)"},
        legend:{orientation:"h",y:-.3}},chartConfig);
    const violations = Number(surface.decreasingVarianceIntervals || 0);
    $("varianceDetail").textContent =
        `${number(surface.matrixNodeCount || 0)} input matrix nodes; ${number(surface.interpolatedNodeCount || 0)} strike-interpolated nodes. `+
        `Decreasing total-variance intervals at fixed model strikes: ${violations}. `+
        `This is a calendar-variance screen only, not a proof of absence of static arbitrage.`;
}
async function run() {
    const gen = ++requestNumber;
    const selectedTicker = ticker.value;
    const collectionId = collection.value.trim();
    if (!collectionId) {status.textContent="Specify a collection ID.";status.className="error";return;}
    button.disabled = true; status.className="";status.textContent="Checking persisted observations and surface eligibility...";
    try {
        if (typeof Plotly === "undefined") throw new Error("Plotly was not loaded.");
        const results = await Promise.all(TICKERS.map(async t => {
            const response = await fetch(`/api/implied-volatility-observations/${encodeURIComponent(collectionId)}/${encodeURIComponent(t)}`);
            if (response.status === 404) return {ticker:t, data:null, assessment:null};
            if (!response.ok) throw new Error(`${t} observations: HTTP ${response.status}`);
            const data = await response.json();
            return {ticker:t, data, assessment:assess(data)};
        }));
        if (gen !== requestNumber) return;
        tableRows("universeBody",results.map(r=>{
            const a=r.assessment;
            return [r.ticker, a?number(a.observations.length):0, a?a.slices.length:0,
                a?a.eligible.length:0, a&&a.overlap?"Yes":"No",
                a?a.summary:"No persisted observations"];
        }));
        const chosen = results.find(r=>r.ticker===selectedTicker);
        if (!chosen.assessment) throw new Error(`No persisted observations found for ${selectedTicker}.`);
        const a = chosen.assessment;
        let surface = null, error = "";
        try {
            const response = await fetch(`/api/volatility-surface/${encodeURIComponent(collectionId)}/${encodeURIComponent(selectedTicker)}`);
            if (response.ok) surface = await response.json();
            else {
                const body = await response.json().catch(()=>({}));
                error = String(body.error || `Surface API returned HTTP ${response.status}`);
            }
        } catch(e) {error=String(e.message || e);}
        if (gen !== requestNumber) return;
        placeSummary(a,error,surface);
        tableRows("slicesBody",a.slices.map(s=>[s.date,s.count,formatStrike(s.min),formatStrike(s.max),
            s.gap===null?"—":(s.gap*100).toFixed(2)+"%",s.eligible?"Yes":"No",s.reason]));
        await Promise.all([plotCoverage(a),plotVariance(surface,error)]);
        status.textContent = `${selectedTicker}: ${a.eligible.length} eligible maturities; ${surface?"QLNet surface built":"QLNet surface unavailable"}.`;
    } catch(e) {
        if(gen===requestNumber) {status.className="error";status.textContent=String(e.message || e);}
    } finally {if(gen===requestNumber) button.disabled=false;}
}
button.addEventListener("click",run);
ticker.addEventListener("change",run);
collection.addEventListener("change",run);
run();
