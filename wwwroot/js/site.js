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
    });
}

const hourStrip = document.getElementById("hour-strip");
const hourDetail = document.getElementById("hour-detail");
const hourPanel = document.getElementById("hour-panel");
const hourScrub = document.getElementById("hour-scrub");
const hourPlay = document.getElementById("hour-play");
const spark = document.getElementById("hour-spark");
const sparkCursor = document.getElementById("spark-cursor");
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
    if (!spark || !sparkCursor || index < 0) return;
    const dots = spark.querySelectorAll(".spark-dot");
    const dot = dots[index];
    if (!dot) return;
    const x = dot.getAttribute("cx");
    const y = dot.getAttribute("cy");
    const line = sparkCursor.querySelector("line");
    const circle = sparkCursor.querySelector("circle");
    if (line) {
        line.setAttribute("x1", x);
        line.setAttribute("x2", x);
    }
    if (circle) {
        circle.setAttribute("cx", x);
        circle.setAttribute("cy", y);
    }
    dots.forEach((d, i) => d.setAttribute("r", i === index ? "5.2" : "3.2"));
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

if (spark) {
    spark.querySelectorAll(".hour-hit").forEach((hit) => {
        hit.addEventListener("click", () => selectHour(Number(hit.dataset.i), true));
        hit.addEventListener("mouseenter", () => selectHour(Number(hit.dataset.i), false));
    });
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
