// Scripts for the "Dynamic content with fetch()" lesson (Pages/Dynamic/Index.cshtml).
// Plain JavaScript, no framework: each feature is a small function calling a page handler.
(() => {
    const root = document.getElementById("dynamic-demo");
    if (!root) {
        return;
    }

    const urls = {
        search: root.dataset.searchUrl,
        stats: root.dataset.statsUrl,
        widget: root.dataset.widgetUrl,
        echo: root.dataset.echoUrl,
    };
    const antiforgeryToken = root.dataset.antiforgeryToken;

    // ---- 1. Live search: the handler returns HTML ----------------------------------------
    const searchInput = document.getElementById("live-search");
    const searchResults = document.getElementById("search-results");
    let searchTimer;
    let searchController;

    async function search(term) {
        searchController?.abort(); // cancel the previous request if it is still running
        searchController = new AbortController();

        try {
            const response = await fetch(`${urls.search}&term=${encodeURIComponent(term)}`, { signal: searchController.signal });
            searchResults.innerHTML = await response.text();
        } catch (error) {
            if (error.name !== "AbortError") {
                searchResults.textContent = "Search failed.";
            }
        }
    }

    searchInput.addEventListener("input", () => {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(() => search(searchInput.value.trim()), 250); // debounce
    });
    search(""); // show the first results right away

    // ---- 2. JSON statistics ----------------------------------------------------------------
    const statsOutput = document.getElementById("stats-json");
    let refreshTimer;

    async function loadStats() {
        const response = await fetch(urls.stats, { headers: { "Accept": "application/json" } });
        const stats = await response.json();
        statsOutput.textContent = JSON.stringify(stats, null, 2);
    }

    document.getElementById("load-stats").addEventListener("click", loadStats);
    document.getElementById("auto-refresh").addEventListener("change", event => {
        clearInterval(refreshTimer);
        if (event.target.checked) {
            loadStats();
            refreshTimer = setInterval(loadStats, 5000);
        }
    });

    // ---- 3. Re-render the view component ---------------------------------------------------
    document.getElementById("refresh-widget").addEventListener("click", async () => {
        const response = await fetch(urls.widget);
        document.getElementById("stats-widget").innerHTML = await response.text();
    });

    // ---- 4. POST JSON with (or without) the anti-forgery token ------------------------------
    const echoResult = document.getElementById("echo-result");

    async function sendEcho(includeToken) {
        const headers = { "Content-Type": "application/json" };
        if (includeToken) {
            headers["RequestVerificationToken"] = antiforgeryToken;
        }

        const response = await fetch(urls.echo, {
            method: "POST",
            headers,
            body: JSON.stringify({ message: document.getElementById("echo-message").value }),
        });

        // Errors without a body are turned into an HTML error page by the status code pages middleware,
        // so only pretty-print JSON and summarise anything else.
        const contentType = response.headers.get("Content-Type") ?? "";
        const body = await response.text();
        const details = contentType.includes("json")
            ? formatJson(body)
            : `(${contentType || "no content type"}, ${body.length} characters)`;
        echoResult.textContent = `HTTP ${response.status}\n${details}`;
    }

    function formatJson(text) {
        try {
            return JSON.stringify(JSON.parse(text), null, 2);
        } catch {
            return text;
        }
    }

    document.getElementById("echo-send").addEventListener("click", () => sendEcho(true));
    document.getElementById("echo-send-no-token").addEventListener("click", () => sendEcho(false));
})();
