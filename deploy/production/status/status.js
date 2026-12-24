"use strict";

const names = ["Acceptant", "Adviseur", "AsyncHypotheek", "Financiele Positie", "Klant", "Security"];
const services = document.querySelector("#services");
const message = document.querySelector("#message");
const time = new Intl.DateTimeFormat("nl-NL", { dateStyle: "short", timeStyle: "medium" });

function render(statuses) {
    const now = Date.now();
    const cards = names.map(name => {
        const samples = (statuses.find(status => status.name === name)?.results ?? [])
            .filter(sample => typeof sample.success === "boolean" && Number.isFinite(Date.parse(sample.timestamp)))
            .sort((a, b) => Date.parse(a.timestamp) - Date.parse(b.timestamp))
            .slice(-60);
        const last = samples.at(-1);
        const fresh = last && now - Date.parse(last.timestamp) <= 180_000;
        const article = document.createElement("article");
        const title = document.createElement("h2");
        title.textContent = name;
        const state = document.createElement("p");
        state.textContent = fresh ? (last.success ? "Beschikbaar" : "Niet beschikbaar") : "Onbekend";
        article.append(title, state);

        if (last) {
            const detail = document.createElement("p");
            const up = samples.filter(sample => sample.success).length;
            detail.textContent = `Laatste meting: ${time.format(new Date(last.timestamp))} · ${up}/${samples.length} metingen beschikbaar`;
            const history = document.createElement("div");
            history.className = "history";
            history.setAttribute("aria-hidden", "true");
            for (const sample of samples) {
                const bar = document.createElement("span");
                if (!sample.success) bar.className = "down";
                bar.title = `${time.format(new Date(sample.timestamp))}: ${sample.success ? "Beschikbaar" : "Niet beschikbaar"}`;
                history.append(bar);
            }
            article.append(detail, history);
        }
        return article;
    });
    services.replaceChildren(...cards);
}

async function refresh() {
    try {
        const response = await fetch("/status/data", { signal: AbortSignal.timeout(10_000) });
        if (!response.ok) throw new Error();
        const statuses = await response.json();
        if (!Array.isArray(statuses)) throw new Error();
        render(statuses);
        message.textContent = "";
    } catch {
        render([]);
        message.textContent = "Statusgegevens zijn momenteel niet beschikbaar.";
    } finally {
        setTimeout(refresh, 60_000);
    }
}

refresh();
