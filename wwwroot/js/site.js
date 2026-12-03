const suggestBox = document.getElementById("suggest");
const searchInput = document.getElementById("city-search");
const unitToggle = document.getElementById("unit-toggle");
const locateBtn = document.getElementById("use-location");

function escapeHtml(value) {
    return String(value ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;");
}

function bindCompareSelect(selectId, lonId, nameId) {
    const select = document.getElementById(selectId);
    const lon = document.getElementById(lonId);
    const name = document.getElementById(nameId);
    if (!select || !lon || !name) return;
    const sync = () => {
        const opt = select.options[select.selectedIndex];
        lon.value = opt.dataset.lon ?? "";
        name.value = opt.dataset.name ?? opt.textContent;
    };
    select.addEventListener("change", sync);
    sync();
}
bindCompareSelect("city-a", "lon-a", "name-a");
bindCompareSelect("city-b", "lon-b", "name-b");

document.querySelectorAll(".persona-nav a").forEach((link) => {
    link.addEventListener("click", () => {
        document.querySelectorAll(".persona-nav a").forEach((a) => a.classList.remove("is-active"));
        link.classList.add("is-active");
    });
});

let suggestTimer = 0;
if (searchInput && suggestBox) {
    searchInput.addEventListener("input", () => {
        clearTimeout(suggestTimer);
        const q = searchInput.value.trim();
        if (q.length < 2) {
            suggestBox.hidden = true;
            suggestBox.innerHTML = "";
            return;
        }
        suggestTimer = window.setTimeout(async () => {
            const res = await fetch(`/Home/Suggest?q=${encodeURIComponent(q)}`);
            if (!res.ok) return;
            const hits = await res.json();
            if (!hits.length) {
                suggestBox.hidden = true;
                return;
            }
            suggestBox.innerHTML = hits
                .map((h) => {
                    const lat = h.latitude ?? h.Latitude;
                    const lon = h.longitude ?? h.Longitude;
                    const name = h.name ?? h.Name;
                    const label = h.displayName ?? h.DisplayName;
                    return `<a href="/Home/Dashboard?lat=${lat}&lon=${lon}&name=${encodeURIComponent(name)}">${escapeHtml(label)}</a>`;
                })
                .join("");
            suggestBox.hidden = false;
        }, 220);
    });
    document.addEventListener("click", (e) => {
        if (!suggestBox.contains(e.target) && e.target !== searchInput) {
            suggestBox.hidden = true;
        }
    });
}

if (locateBtn) {
    locateBtn.addEventListener("click", () => {
        if (!navigator.geolocation) {
            locateBtn.textContent = "Location unavailable";
            return;
        }
        locateBtn.textContent = "Finding…";
        navigator.geolocation.getCurrentPosition(
            (pos) => {
                const { latitude, longitude } = pos.coords;
                window.location.href = `/Home/Dashboard?lat=${latitude}&lon=${longitude}&name=${encodeURIComponent("My location")}`;
            },
            () => {
                locateBtn.textContent = "Location blocked";
            }
        );
    });
}

function applyUnits(useF) {
    document.querySelectorAll("[data-c]").forEach((el) => {
        const c = Number(el.getAttribute("data-c"));
        if (Number.isNaN(c)) return;
        if (useF) {
            el.textContent = `${Math.round((c * 9) / 5 + 32)}°`;
        } else {
            el.textContent = `${Math.round(c)}°`;
        }
    });
    if (unitToggle) {
        unitToggle.textContent = useF ? "°F" : "°C";
        unitToggle.setAttribute("aria-pressed", useF ? "true" : "false");
    }
    localStorage.setItem("mausam-units", useF ? "F" : "C");
}

const useF = localStorage.getItem("mausam-units") === "F";
applyUnits(useF);
if (unitToggle) {
    unitToggle.addEventListener("click", () => {
        applyUnits(localStorage.getItem("mausam-units") !== "F");
        const active = document.querySelector(".hour-card.is-active");
        if (active) fillHourDetail(active);
        if (window.hourChart) window.hourChart.render();
    });
}

const hourStrip = document.getElementById("hour-strip");
const hourDetail = document.getElementById("hour-detail");
const hourPanel = document.getElementById("hour-panel");
const hourScrub = document.getElementById("hour-scrub");
const hourPlay = document.getElementById("hour-play");
document.querySelectorAll("[data-scroll]").forEach((btn) => {
    btn.addEventListener("click", () => {
        if (!hourStrip) return;
        hourStrip.scrollBy({ left: Number(btn.dataset.scroll) * 280, behavior: "smooth" });
    });
});

function formatTemp(c) {
    const n = Number(c);
    if (Number.isNaN(n)) return "—";
    const useF = localStorage.getItem("mausam-units") === "F";
    return useF ? `${Math.round((n * 9) / 5 + 32)}°` : `${Math.round(n)}°`;
}

function setText(id, value) {
    const el = document.getElementById(id);
    if (el) el.textContent = value;
}

function fillHourDetail(card, index) {
    if (!hourDetail || !card) return;
    const feels = formatTemp(card.dataset.feels);
    hourDetail.hidden = false;
    setText("hd-when", `${card.dataset.icon || ""} ${card.dataset.day || ""} · ${card.dataset.time || ""}`.trim());
    setText("hd-sky", card.dataset.cond || "—");
    const tempEl = document.getElementById("hd-temp");
    if (tempEl) {
        tempEl.setAttribute("data-c", card.dataset.c || "0");
        tempEl.textContent = formatTemp(card.dataset.c);
    }
    setText("hd-feels", `feels ${feels}`);
    setText("hd-wear", card.dataset.wear || "");
    setText("hd-out", card.dataset.out || "");
    setText("hd-rain", `${card.dataset.rain || "0"}%`);
    setText("hd-uv", card.dataset.uv || "—");
    setText("hd-wind", `${card.dataset.wind || "0"} km/h ${card.dataset.dir || ""}`.trim());
    setText("hd-hum", `${card.dataset.hum || "0"}%`);
    setText("hd-vis", `${card.dataset.vis || "0"} km`);
    setText("hd-cloud", `${card.dataset.cloud || "0"}%`);
    setText("hd-comfort", card.dataset.comfort || "—");
    setText("hd-mm", `${card.dataset.mm || "0"} mm`);
    const tags = document.getElementById("hd-tags");
    if (tags) {
        const bits = [];
        if (Number(card.dataset.rain) >= 40) bits.push("Carry rain cover");
        if (Number(card.dataset.uv) >= 6) bits.push("Sun protection");
        if (Number(card.dataset.wind) >= 28) bits.push("Breezy");
        if (Number(card.dataset.comfort) >= 75) bits.push("Great outdoors");
        if (card.classList.contains("is-night")) bits.push("Night hours");
        tags.innerHTML = bits.map((b) => `<span class="chip ghost-chip">${escapeHtml(b)}</span>`).join("");
    }
    moveSparkCursor(index ?? [...hourStrip.querySelectorAll(".hour-card")].indexOf(card));
    if (hourScrub && index != null) hourScrub.value = String(index);
}

function moveSparkCursor(index) {
    if (window.hourChart) window.hourChart.setCursor(index);
}

function selectHour(index, scrollIntoView) {
    if (!hourStrip) return;
    const cards = [...hourStrip.querySelectorAll(".hour-card")];
    const card = cards[index];
    if (!card) return;
    cards.forEach((c) => c.classList.remove("is-active"));
    card.classList.add("is-active");
    fillHourDetail(card, index);
    document.querySelectorAll(".hour-mark").forEach((mark) => {
        mark.classList.toggle("is-on", mark.dataset.markTime === card.dataset.time);
    });
    if (scrollIntoView) {
        card.scrollIntoView({ behavior: "smooth", inline: "center", block: "nearest" });
    }
}

if (hourStrip) {
    const cards = [...hourStrip.querySelectorAll(".hour-card")];
    cards.forEach((card, i) => {
        card.addEventListener("click", () => selectHour(i, false));
    });
    if (cards.length) selectHour(0, false);
}

if (hourScrub) {
    hourScrub.addEventListener("input", () => selectHour(Number(hourScrub.value), true));
}

document.querySelectorAll(".hour-mark").forEach((mark) => {
    mark.addEventListener("click", () => {
        const cards = [...(hourStrip?.querySelectorAll(".hour-card") ?? [])];
        const idx = cards.findIndex((c) => c.dataset.time === mark.dataset.markTime);
        if (idx >= 0) selectHour(idx, true);
    });
});

let playTimer = 0;
if (hourPlay && hourStrip) {
    hourPlay.addEventListener("click", () => {
        const running = hourPlay.getAttribute("aria-pressed") === "true";
        if (running) {
            window.clearInterval(playTimer);
            hourPlay.setAttribute("aria-pressed", "false");
            hourPlay.textContent = "Play timeline";
            return;
        }
        hourPlay.setAttribute("aria-pressed", "true");
        hourPlay.textContent = "Pause";
        playTimer = window.setInterval(() => {
            const cards = hourStrip.querySelectorAll(".hour-card");
            const current = [...cards].findIndex((c) => c.classList.contains("is-active"));
            const next = (current + 1) % cards.length;
            selectHour(next, true);
        }, 850);
    });
}

if (hourPanel) {
    hourPanel.addEventListener("keydown", (e) => {
        if (e.key !== "ArrowRight" && e.key !== "ArrowLeft") return;
        const cards = hourStrip?.querySelectorAll(".hour-card") ?? [];
        const current = [...cards].findIndex((c) => c.classList.contains("is-active"));
        const next = e.key === "ArrowRight" ? Math.min(cards.length - 1, current + 1) : Math.max(0, current - 1);
        selectHour(next, true);
        e.preventDefault();
    });
}

/* ------------------------------------------------------------------
   Advanced 24-hour chart: metric tabs, axes, night bands, hover cursor,
   and the best-window planner (Run / Walk / Event).
------------------------------------------------------------------ */
window.hourChart = (() => {
    const host = document.getElementById("hour-chart");
    if (!host || !hourStrip) return null;
    const cards = [...hourStrip.querySelectorAll(".hour-card")];
    const N = cards.length;
    if (N < 2) return null;

    const num = (c, k) => Number(c.dataset[k]);
    const isF = () => localStorage.getItem("mausam-units") === "F";
    const T = (v) => (isF() ? (v * 9) / 5 + 32 : v);

    const METRICS = {
        temp: { name: "Temperature", unit: "°", get: (c) => T(num(c, "c")) },
        feels: { name: "Feels like", unit: "°", get: (c) => T(num(c, "feels")) },
        rain: { name: "Rain chance", unit: "%", get: (c) => num(c, "rain"), min: 0, max: 100 },
        wind: { name: "Wind", unit: " km/h", get: (c) => num(c, "wind"), min: 0 },
        uv: { name: "UV index", unit: "", get: (c) => num(c, "uv"), min: 0 },
        hum: { name: "Humidity", unit: "%", get: (c) => num(c, "hum"), min: 0, max: 100 }
    };

    const PLANS = {
        run: { name: "run", ideal: [8, 22], night: 15, rain: 0.7 },
        walk: { name: "walk", ideal: [12, 28], night: 30, rain: 0.6 },
        event: { name: "outdoor event", ideal: [16, 30], night: 45, rain: 0.8 }
    };

    const W = 960, H = 300, L = 46, R = 22, TOP = 28, BOT = 36;
    const iw = W - L - R, ih = H - TOP - BOT, step = iw / (N - 1);
    const x = (i) => L + i * step;

    let metric = "temp", plan = "run", cur = 0, win = null, ys = [], vals = [];

    const night = (c) => c.classList.contains("is-night");

    const addH = (t, h) => {
        const [hh, mm] = t.split(":").map(Number);
        return `${String((hh + h) % 24).padStart(2, "0")}:${String(mm).padStart(2, "0")}`;
    };

    function score(c, p) {
        let s = 100 - num(c, "rain") * p.rain;
        const t = num(c, "feels");
        if (t < p.ideal[0]) s -= (p.ideal[0] - t) * 3;
        if (t > p.ideal[1]) s -= (t - p.ideal[1]) * 4;
        const w = num(c, "wind");
        if (w > 20) s -= (w - 20) * 0.8;
        const uv = num(c, "uv");
        if (uv > 7) s -= (uv - 7) * 5;
        if (night(c)) s -= p.night;
        return Math.max(0, Math.round(s));
    }

    function findWindow() {
        const p = PLANS[plan], len = 3, sc = cards.map((c) => score(c, p));
        let best = { i: 0, avg: -1 };
        for (let i = 0; i + len <= N; i++) {
            const avg = sc.slice(i, i + len).reduce((a, b) => a + b, 0) / len;
            if (avg > best.avg) best = { i, avg };
        }
        win = { i: best.i, len, score: Math.round(best.avg) };
        const start = cards[win.i].dataset.time;
        const end = addH(cards[win.i + len - 1].dataset.time, 1);
        const verdict =
            win.score >= 75 ? "Go for it." : win.score >= 50 ? "Workable, keep a backup." : "Conditions are poor all day.";
        const note = document.getElementById("plan-note");
        if (note) note.textContent = `Best ${p.name} window: ${start}–${end} (score ${win.score}/100). ${verdict}`;
    }

    function scale() {
        const m = METRICS[metric];
        vals = cards.map(m.get);
        let lo = Math.min(...vals), hi = Math.max(...vals);
        if (m.min !== undefined) lo = m.min;
        else lo = Math.floor(lo - 1);
        hi = m.max !== undefined ? m.max : Math.max(Math.ceil(hi + 1), lo + 4);
        if (hi - lo < 1) hi = lo + 1;
        return { lo, hi };
    }

    function render() {
        findWindow();
        const m = METRICS[metric], { lo, hi } = scale();
        const y = (v) => TOP + ih - ((v - lo) / (hi - lo)) * ih;
        ys = vals.map(y);

        let svg = `<svg viewBox="0 0 ${W} ${H}" xmlns="http://www.w3.org/2000/svg">`;

        // night bands
        for (let i = 0; i < N; i++) {
            if (!night(cards[i])) continue;
            let j = i;
            while (j + 1 < N && night(cards[j + 1])) j++;
            const x0 = Math.max(L, x(i) - step / 2), x1 = Math.min(W - R, x(j) + step / 2);
            svg += `<rect class="night" x="${x0}" y="${TOP}" width="${x1 - x0}" height="${ih}"/>`;
            i = j;
        }

        // gridlines + y labels
        for (let k = 0; k <= 4; k++) {
            const v = lo + ((hi - lo) * k) / 4, yy = y(v);
            svg += `<line class="grid" x1="${L}" x2="${W - R}" y1="${yy}" y2="${yy}"/><text x="${L - 8}" y="${yy + 4}" text-anchor="end">${Math.round(v * 10) / 10}${m.unit.trim()}</text>`;
        }

        // best-window band
        const wx0 = x(win.i) - step / 2, wx1 = x(win.i + win.len - 1) + step / 2;
        svg += `<rect class="win" x="${Math.max(L, wx0)}" y="${TOP}" width="${Math.min(W - R, wx1) - Math.max(L, wx0)}" height="${ih}" rx="8"/><text class="ext" x="${(wx0 + wx1) / 2}" y="${TOP - 10}" text-anchor="middle">Best ${PLANS[plan].name}</text>`;

        // rain bars + x labels
        cards.forEach((c, i) => {
            const p = metric === "rain" ? vals[i] : num(c, "rain");
            const h = metric === "rain" ? ih * (p / 100) : ih * 0.32 * (p / 100);
            if (h > 0.5) svg += `<rect class="bar" x="${x(i) - 6}" y="${TOP + ih - h}" width="12" height="${h}" rx="3"/>`;
            if (i % 3 === 0) svg += `<text x="${x(i)}" y="${H - 12}" text-anchor="middle">${c.dataset.time}</text>`;
        });

        // smooth line + extremes
        if (metric !== "rain") {
            let d = `M ${x(0)} ${ys[0]}`;
            for (let i = 1; i < N; i++) {
                const mx = (x(i - 1) + x(i)) / 2;
                d += ` C ${mx} ${ys[i - 1]} ${mx} ${ys[i]} ${x(i)} ${ys[i]}`;
            }
            svg += `<path d="${d} L ${x(N - 1)} ${TOP + ih} L ${x(0)} ${TOP + ih} Z" fill="rgba(47,107,82,.12)"/><path class="line" d="${d}"/>`;
            const mx = vals.indexOf(Math.max(...vals)), mn = vals.indexOf(Math.min(...vals));
            [[mx, -9], [mn, 18]].forEach(([i, off]) => {
                svg += `<circle cx="${x(i)}" cy="${ys[i]}" r="4" fill="#1f4a3a"/><text class="ext" x="${x(i)}" y="${ys[i] + off}" text-anchor="middle">${Math.round(vals[i] * 10) / 10}${m.unit.trim()}</text>`;
            });
        }

        svg += `<text class="ext" x="${x(0) + 4}" y="${TOP + 12}">Now</text>`;
        svg += `<g id="cur"><line class="cur-line" id="cur-line" x1="0" x2="0" y1="${TOP}" y2="${TOP + ih}"/><circle class="cur-dot" id="cur-dot" r="6" cx="0" cy="0"/><text class="tip" id="cur-tip" y="${TOP + 14}"></text></g></svg>`;
        host.innerHTML = svg;

        const el = host.querySelector("svg");
        const idxAt = (e) => {
            const r = el.getBoundingClientRect();
            const px = ((e.clientX - r.left) * W) / r.width;
            return Math.min(N - 1, Math.max(0, Math.round((px - L) / step)));
        };
        el.addEventListener("pointermove", (e) => selectHour(idxAt(e), false));
        el.addEventListener("click", (e) => selectHour(idxAt(e), true));
        setCursor(cur);
    }

    function setCursor(i) {
        cur = i;
        const line = document.getElementById("cur-line");
        const dot = document.getElementById("cur-dot");
        const tip = document.getElementById("cur-tip");
        if (!line || !dot || !tip || ys[i] === undefined) return;
        const m = METRICS[metric], v = Math.round(vals[i] * 10) / 10;
        line.setAttribute("x1", x(i));
        line.setAttribute("x2", x(i));
        dot.setAttribute("cx", x(i));
        dot.setAttribute("cy", ys[i]);
        const right = i > N * 0.7;
        tip.setAttribute("x", x(i) + (right ? -10 : 10));
        tip.setAttribute("text-anchor", right ? "end" : "start");
        tip.textContent = `${cards[i].dataset.time} · ${v}${m.unit.trim()}`;
    }

    document.querySelectorAll("#metric-tabs button").forEach((b) =>
        b.addEventListener("click", () => {
            metric = b.dataset.metric;
            document.querySelectorAll("#metric-tabs button").forEach((o) => o.classList.toggle("is-on", o === b));
            render();
        })
    );

    document.querySelectorAll("#plan-tabs button").forEach((b) =>
        b.addEventListener("click", () => {
            plan = b.dataset.plan;
            document.querySelectorAll("#plan-tabs button").forEach((o) => o.classList.toggle("is-on", o === b));
            render();
        })
    );

    const api = { render, setCursor };
    window.hourChart = api;
    render();
    return api;
})();