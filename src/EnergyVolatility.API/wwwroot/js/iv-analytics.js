"use strict";
const tickerInput = document.getElementById("ticker");
const collectionInput = document.getElementById("collection");
const expirationFilter = document.getElementById("expirationFilter");
const typeFilter = document.getElementById("typeFilter");
const ivLimit = document.getElementById("ivLimit");
const xAxis = document.getElementById("xAxis");
const loadButton = document.getElementById("loadIV");
const statusElement = document.getElementById("status");
const nextPage = document.getElementById("nextPage");
const previousPage = document.getElementById("previousPage");
const plotIds = ["ivHistogram", "ivBox", "ivSkew", "ivTerm", "ivTypes", "ivErrors", "ivParity", "ivTime"];
const palette = {call: "#60a5fa", put: "#fbbf24"};
const chartConfig = {responsive: true, displaylogo: false};
let observations = [];
let currentPage = 0;
let requestSequence = 0;

const finite = v => v !== null && v !== undefined && Number.isFinite(Number(v));
const percent = v => finite(v) ? (100 * Number(v)).toFixed(2) + "%" : "—";
const money = v => finite(v) ? "$" + Number(v).toFixed(3) : "—";
const decimal = (v, n=4) => finite(v) ? Number(v).toFixed(n) : "—";
const median = values => {
    const v = [...values].sort((a,b) => a-b);
    if (!v.length) return null;
    const m = Math.floor(v.length / 2);
    return v.length % 2 ? v[m] : (v[m-1] + v[m])/2;
};
const expiry = v => String(v || "").substring(0,10);
const valid = o => finite(o.impliedVolatility) && Number(o.impliedVolatility) > 0 &&
    finite(o.moneyness) && finite(o.timeToMaturity);
const optionType = o => String(o.optionType || "").toLowerCase();

function chartLayout(extra={}) {
    return {
        paper_bgcolor: "#131d2c", plot_bgcolor: "#131d2c",
        font: {color: "#e2e8f0"},
        margin: {l: 66, r: 22, t: 30, b: 68},
        xaxis: {gridcolor: "#334155", zerolinecolor: "#334155"},
        yaxis: {gridcolor: "#334155", zerolinecolor: "#334155"},
        legend: {orientation: "h", y: -0.28},
        ...extra
    };
}
function setText(id,value) {document.getElementById(id).textContent = String(value);}
function showEmpty(message) {
    for (const id of plotIds) {
        Plotly.react(id, [], chartLayout({annotations:[{
            text: message, showarrow: false, xref: "paper", yref: "paper", x: .5, y: .5,
            font:{color:"#94a3b8",size:13}
        }]}), chartConfig);
    }
}
function populateExpirations(rows) {
    const before = expirationFilter.value;
    const dates = [...new Set(rows.map(o=>expiry(o.expirationDate)))].sort();
    expirationFilter.replaceChildren(new Option("All expirations", ""));
    for (const date of dates) expirationFilter.add(new Option(date,date));
    expirationFilter.value = dates.includes(before) ? before : "";
}
function filteredRows() {
    const exp = expirationFilter.value;
    const type = typeFilter.value;
    const upper = ivLimit.value ? Number(ivLimit.value) : Infinity;
    return observations.filter(o => (!exp || expiry(o.expirationDate) === exp)
        && (!type || optionType(o) === type)
        && Number(o.impliedVolatility) <= upper);
}
function setMetrics(rows) {
    const vols=rows.map(o=>Number(o.impliedVolatility));
    const errors=rows.map(o=>o.pricingError).filter(finite).map(x=>Math.abs(Number(x)));
    const avg=vols.length ? vols.reduce((a,b)=>a+b,0)/vols.length : null;
    setText("count",rows.length.toLocaleString());
    setText("meanIV",percent(avg));
    setText("medianIV",percent(median(vols)));
    setText("rangeIV",vols.length ? percent(Math.min(...vols)) + " / " + percent(Math.max(...vols)) : "—");
    setText("callPut",`${rows.filter(o=>optionType(o)==="call").length} / ${rows.filter(o=>optionType(o)==="put").length}`);
    setText("meanError",errors.length ? (errors.reduce((a,b)=>a+b,0)/errors.length).toExponential(3) : "—");
}
function renderTable(rows) {
    const pageSize=20;
    const pages=Math.max(1,Math.ceil(rows.length/pageSize));
    currentPage=Math.max(0,Math.min(currentPage,pages-1));
    const body=document.getElementById("ivTableBody");
    const fragment=document.createDocumentFragment();
    for(const row of rows.slice(currentPage*pageSize,(currentPage+1)*pageSize)) {
        const tr=document.createElement("tr");
        const cells=[row.contractSymbol,expiry(row.expirationDate),row.optionType,
            money(row.strikePrice),decimal(row.moneyness),percent(row.impliedVolatility),
            money(row.marketOptionPrice),money(row.modelOptionPrice),
            finite(row.pricingError)?Number(row.pricingError).toExponential(3):"—"];
        for (const value of cells) {
            const td=document.createElement("td"); td.textContent=String(value ?? "—"); tr.appendChild(td);
        }
        fragment.appendChild(tr);
    }
    body.replaceChildren(fragment);
    setText("tableSummary",`${rows.length.toLocaleString()} filtered contracts`);
    setText("pageLabel",`${currentPage+1} / ${pages}`);
    previousPage.disabled=currentPage===0;
    nextPage.disabled=currentPage>=pages-1;
}
async function draw(rows) {
    setMetrics(rows);
    renderTable(rows);
    if(!rows.length) {showEmpty("No observations match the selected filters");return;}
    const calls=rows.filter(o=>optionType(o)==="call");
    const puts=rows.filter(o=>optionType(o)==="put");
    const y=o=>100*Number(o.impliedVolatility);
    const group=(values,transform)=>values.map(transform);
    const splitTraces=(build)=>[{items:calls,name:"Calls",color:palette.call},
                                   {items:puts,name:"Puts",color:palette.put}]
        .filter(g=>g.items.length).map(g=>build(g));
    const expDates=[...new Set(rows.map(o=>expiry(o.expirationDate)))].sort();
    const byExpiry=expDates.map(date=>rows.filter(o=>expiry(o.expirationDate)===date));
    const byType=splitTraces(g=>({type:"histogram",x:group(g.items,y),name:g.name,
        marker:{color:g.color},opacity:.67,nbinsx:35}));
    await Plotly.react("ivHistogram",byType,chartLayout({barmode:"overlay",
        xaxis:{title:"Implied volatility (%)",gridcolor:"#334155"},yaxis:{title:"Frequency",gridcolor:"#334155"}}),chartConfig);
    await Plotly.react("ivBox",expDates.map((date,index)=>({type:"box",name:date,
        y:byExpiry[index].map(y),boxpoints:"outliers",marker:{color: index%2?palette.put:palette.call},
        line:{color:index%2?palette.put:palette.call}})),chartLayout({showlegend:false,
        xaxis:{title:"Expiration",tickangle:-45},yaxis:{title:"IV (%)",gridcolor:"#334155"}}),chartConfig);
    const useStrike=xAxis.value==="strike";
    const skewTraces=splitTraces(g=>({type:"scattergl",mode:"markers",name:g.name,
        x:group(g.items,o=>Number(useStrike?o.strikePrice:o.moneyness)),y:group(g.items,y),
        customdata:g.items.map(o=>[o.contractSymbol,expiry(o.expirationDate)]),
        marker:{color:g.color,size:8,opacity:.72},
        hovertemplate:"%{customdata[0]}<br>Expiration: %{customdata[1]}<br>X: %{x:.4f}<br>IV: %{y:.2f}%<extra>%{fullData.name}</extra>"}));
    await Plotly.react("ivSkew",skewTraces,chartLayout({
        xaxis:{title:useStrike?"Strike price":"Spot moneyness (K/S)",gridcolor:"#334155"},
        yaxis:{title:"IV (%)",gridcolor:"#334155"}}),chartConfig);
    const termMedian=byExpiry.map(group=>100*median(group.map(o=>Number(o.impliedVolatility))));
    await Plotly.react("ivTerm",[{type:"scatter",mode:"lines+markers",name:"All strikes median",
        x:expDates,y:termMedian,line:{color:"#34d399",width:2},marker:{size:8},
        customdata:byExpiry.map(g=>g.length),
        hovertemplate:"%{x}<br>Median: %{y:.2f}%<br>Quotes: %{customdata}<extra></extra>"}],
        chartLayout({xaxis:{title:"Expiration",type:"date",gridcolor:"#334155"},
        yaxis:{title:"Median IV (%)",gridcolor:"#334155"}}),chartConfig);
    await Plotly.react("ivTypes",splitTraces(g=>({type:"box",name:g.name,y:group(g.items,y),
        boxpoints:"outliers",marker:{color:g.color},line:{color:g.color}})),
        chartLayout({yaxis:{title:"IV (%)",gridcolor:"#334155"}}),chartConfig);
    const withErrors=rows.filter(o=>finite(o.pricingError));
    await Plotly.react("ivErrors",[{type:"histogram",x:withErrors.map(o=>Math.abs(Number(o.pricingError))),
        marker:{color:"#34d399"},nbinsx:35,hovertemplate:"Absolute error: %{x:.3e}<br>Count: %{y}<extra></extra>"}],
        chartLayout({xaxis:{title:"|Market price − Model price|",tickformat:".1e",gridcolor:"#334155"},
        yaxis:{title:"Frequency",gridcolor:"#334155"}}),chartConfig);
    const priced=rows.filter(o=>finite(o.marketOptionPrice)&&finite(o.modelOptionPrice));
    const prices=priced.flatMap(o=>[Number(o.marketOptionPrice),Number(o.modelOptionPrice)]);
    const top=prices.length?Math.max(...prices)*1.05:1;
    await Plotly.react("ivParity",[{
        type:"scattergl",mode:"markers",name:"Quotes",x:priced.map(o=>Number(o.marketOptionPrice)),
        y:priced.map(o=>Number(o.modelOptionPrice)),marker:{color:"#60a5fa",size:7,opacity:.7},
        text:priced.map(o=>o.contractSymbol),hovertemplate:"%{text}<br>Market: %{x:.4f}<br>Model: %{y:.4f}<extra></extra>"
    },{type:"scatter",mode:"lines",name:"Exact agreement",x:[0,top],y:[0,top],
        line:{color:"#fbbf24",dash:"dash"},hoverinfo:"skip"}],chartLayout({
        xaxis:{title:"Market option price ($)",gridcolor:"#334155"},
        yaxis:{title:"Model option price ($)",gridcolor:"#334155"}}),chartConfig);
    await Plotly.react("ivTime",splitTraces(g=>({type:"scattergl",mode:"markers",name:g.name,
        x:g.items.map(o=>Number(o.timeToMaturity)),y:g.items.map(y),
        marker:{color:g.color,size:7,opacity:.65},
        text:g.items.map(o=>o.contractSymbol),
        hovertemplate:"%{text}<br>T: %{x:.3f} years<br>IV: %{y:.2f}%<extra>%{fullData.name}</extra>"})),
        chartLayout({xaxis:{title:"Time to maturity (years)",gridcolor:"#334155"},
        yaxis:{title:"IV (%)",gridcolor:"#334155"}}),chartConfig);
}
async function updateFiltered() {
    if(typeof Plotly === "undefined") {statusElement.className="error";statusElement.textContent="Plotly not loaded";return;}
    const rows=filteredRows();
    try {await draw(rows);} catch(error) {statusElement.className="error";statusElement.textContent=error.message;}
}
async function loadObservations() {
    const ticker=tickerInput.value;
    const collection=collectionInput.value.trim();
    if(!collection) {statusElement.className="error";statusElement.textContent="Enter a collection.";return;}
    const seq=++requestSequence;
    loadButton.disabled=true;
    statusElement.className="";
    statusElement.textContent=`Loading ${ticker} persisted observations...`;
    try {
        const url=`/api/implied-volatility-observations/${encodeURIComponent(collection)}/${encodeURIComponent(ticker)}`;
        const response=await fetch(url);
        if(response.status===404) throw new Error(`No persisted observations for ${ticker} in ${collection}`);
        if(!response.ok) throw new Error(`HTTP ${response.status} loading observations`);
        const data=await response.json();
        if(seq!==requestSequence)return;
        if(!Array.isArray(data.observations)) throw new Error("Invalid observations API response");
        observations=data.observations.filter(valid);
        currentPage=0;
        populateExpirations(observations);
        await updateFiltered();
        if(seq===requestSequence && statusElement.className!=="error") {
            statusElement.textContent=`${ticker}: ${observations.length.toLocaleString()} persisted observations loaded • ${filteredRows().length.toLocaleString()} visible`;
        }
    } catch(error) {
        if(seq!==requestSequence)return;
        observations=[];
        populateExpirations([]);
        await updateFiltered();
        statusElement.className="error";
        statusElement.textContent=error.message;
    } finally {if(seq===requestSequence)loadButton.disabled=false;}
}
loadButton.addEventListener("click",loadObservations);
tickerInput.addEventListener("change",loadObservations);
collectionInput.addEventListener("change",loadObservations);
for(const filter of [expirationFilter,typeFilter,ivLimit,xAxis]) {
    filter.addEventListener("change",()=>{currentPage=0;updateFiltered();});
}
previousPage.addEventListener("click",()=>{currentPage--;renderTable(filteredRows());});
nextPage.addEventListener("click",()=>{currentPage++;renderTable(filteredRows());});
loadObservations();
