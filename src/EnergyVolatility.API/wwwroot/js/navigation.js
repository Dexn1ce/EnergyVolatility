(() => {
    "use strict";
    const root = document.querySelector("main.dashboard");
    if (!root) return;
    const currentPage = ["overview", "surface", "market-data", "data-quality", "iv-analytics", "volatility-smile", "diagnostics"].includes(document.body.dataset.page)
        ? document.body.dataset.page : "surface";
    const defaults = {ticker: "XOM", collection: "20261210T062525Z"};
    const query = new URLSearchParams(window.location.search);
    const selector = document.getElementById("ticker");
    const collection = document.getElementById("collection");

    const requestedTicker = (query.get("ticker") || defaults.ticker).toUpperCase();
    if (selector && Array.from(selector.options).some(o => o.value === requestedTicker)) {
        selector.value = requestedTicker;
    }
    if (collection && query.has("collection")) {
        collection.value = query.get("collection");
    }

    const frame = document.createElement("div");
    frame.className = "app-shell";
    const aside = document.createElement("aside");
    aside.className = "app-sidebar";
    aside.innerHTML = `
      <div class="app-brand"><strong>EnergyVolatility</strong><small>Quantitative Research Platform</small></div>
      <nav aria-label="Dashboard pages" class="app-nav">
        <a data-page="overview" href="/pages/overview.html">Market Overview</a>
        <a data-page="surface" href="/index.html">Volatility Surface</a>
        <div class="app-nav-group">Next dashboards</div>
        <a data-page="market-data" href="/pages/market-data.html">Market Data Explorer</a>
        <a data-page="data-quality" href="/pages/data-quality.html">Data Quality</a>
        <a data-page="iv-analytics" href="/pages/iv-analytics.html">IV Analytics</a>
        <a data-page="volatility-smile" href="/pages/volatility-smile.html">Volatility Smile</a>
        <a data-page="diagnostics" href="/pages/diagnostics.html">Diagnostics</a>
      </nav>`;
    aside.querySelector(`[data-page="${currentPage}"]`).setAttribute("aria-current", "page");
    root.parentNode.insertBefore(frame, root);
    frame.append(aside, root);

    function selectedFilters() {
        return {
            ticker: selector?.value || query.get("ticker") || defaults.ticker,
            collection: collection?.value.trim() || query.get("collection") || defaults.collection
        };
    }
    function updateLinks() {
        const {ticker, collection} = selectedFilters();
        for (const link of aside.querySelectorAll("a[data-page]")) {
            const target = new URL(link.getAttribute("href"), window.location.origin);
            target.searchParams.set("ticker", ticker);
            target.searchParams.set("collection", collection);
            link.href = target.pathname + target.search;
        }
    }
    function persistPageFilters() {
        const {ticker, collection} = selectedFilters();
        const url = new URL(window.location.href);
        url.searchParams.set("ticker", ticker);
        url.searchParams.set("collection", collection);
        history.replaceState(null, "", url.pathname + url.search);
        updateLinks();
    }
    selector?.addEventListener("change", persistPageFilters);
    collection?.addEventListener("change", persistPageFilters);
    updateLinks();
})();
