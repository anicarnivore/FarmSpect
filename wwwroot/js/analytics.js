(() => {
    const filterForm = document.getElementById("analyticsFilterForm");
    const activeTabInput = document.getElementById("activeTabInput");
    const cropSelect = document.getElementById("cropSelect");
    const regionSelect = document.getElementById("regionSelect");
    const citySelect = document.getElementById("citySelect");

    const citiesDataEl = document.getElementById("fsCitiesData");
    const citiesByRegion = citiesDataEl ? JSON.parse(citiesDataEl.textContent || "{}") : {};

    const analyticsDataEl = document.getElementById("fsAnalyticsData");
    const config = analyticsDataEl ? JSON.parse(analyticsDataEl.textContent || "{}") : null;

    // 1. Filter Tabs & Dropdown Auto-Submit
    if (filterForm && activeTabInput) {
        document.querySelectorAll(".fs-tab-btn[data-tab]").forEach((btn) => {
            btn.addEventListener("click", () => {
                activeTabInput.value = btn.dataset.tab || "compare";
                filterForm.submit();
            });
        });

        if (cropSelect) {
            cropSelect.addEventListener("change", () => filterForm.submit());
        }

        if (regionSelect) {
            regionSelect.addEventListener("change", () => {
                if (citySelect) {
                    const nextCities = citiesByRegion[regionSelect.value] || [];
                    citySelect.innerHTML = "";
                    nextCities.forEach((c) => {
                        const opt = document.createElement("option");
                        opt.value = c;
                        opt.textContent = c;
                        citySelect.appendChild(opt);
                    });
                }
                filterForm.submit();
            });
        }

        if (citySelect) {
            citySelect.addEventListener("change", () => filterForm.submit());
        }
    }

    // 2. On-the-Spot Offer Checker (Live Server Evaluation + Color-Coded Verdict)
    const offerForm = document.getElementById("offerCheckerForm");
    const offerInput = document.getElementById("buyerOfferInput");
    const offerRegionSelect = document.getElementById("offerRegionSelect");
    const offerErrorBox = document.getElementById("offerErrorBox");
    const offerVerdictBox = document.getElementById("offerVerdictBox");
    const offerVerdictBadge = document.getElementById("offerVerdictBadge");
    const offerDeltaText = document.getElementById("offerDeltaText");
    const offerGuidanceText = document.getElementById("offerGuidanceText");
    const offerFloorRow = document.getElementById("offerFloorRow");
    const offerBenchmarkBadge = document.getElementById("offerBenchmarkBadge");
    const exportBtn = document.getElementById("exportSummaryBtn");
    const exportStatusText = document.getElementById("exportStatusText");

    let latestEvaluation = null;

    function formatPeso(val) {
        return `₱${Number(val || 0).toLocaleString("en-PH", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
    }

    function showOfferError(msg) {
        if (!offerErrorBox || !offerVerdictBox) return;
        offerErrorBox.textContent = msg;
        offerErrorBox.classList.remove("d-none");
        offerVerdictBox.classList.add("d-none");
        latestEvaluation = null;
    }

    function renderEvaluation(result) {
        if (!config || !offerVerdictBox) return;
        offerErrorBox.classList.add("d-none");

        if (!result.isValid) {
            showOfferError(result.errorMessage || config.i18n.invalidOffer);
            return;
        }

        latestEvaluation = result;

        // Update active benchmark badge if user switched regions on Compare Regions tab
        if (offerBenchmarkBadge && result.benchmarkLabel) {
            offerBenchmarkBadge.textContent = `${config.i18n.benchmark || "Benchmark"}: ${result.benchmarkLabel}`;
        }

        offerVerdictBox.classList.remove("d-none", "fs-verdict-below", "fs-verdict-fair", "fs-verdict-strong");

        const absPeso = Math.abs(result.diffFromAvgPeso);
        const absPct = Math.abs(result.diffFromAvgPercent);
        const sign = result.diffFromAvgPeso >= 0 ? "+" : "-";

        if (result.verdictCode === "below") {
            offerVerdictBox.classList.add("fs-verdict-below");
            offerVerdictBadge.innerHTML = `<i class="bi bi-exclamation-triangle-fill me-1"></i>${config.i18n.verdictBelow}`;
            offerDeltaText.textContent = `${config.i18n.deficitLabel} ${formatPeso(absPeso)} (${absPct.toFixed(1)}%)`;
            offerGuidanceText.textContent = config.i18n.guidanceBelow;
            offerFloorRow.textContent = `${config.i18n.fairFloorLabel}: ${formatPeso(result.recommendedFairFloor)}/kg`;
            offerFloorRow.classList.remove("d-none");
        } else if (result.verdictCode === "strong") {
            offerVerdictBox.classList.add("fs-verdict-strong");
            offerVerdictBadge.innerHTML = `<i class="bi bi-graph-up-arrow me-1"></i>${config.i18n.verdictStrong}`;
            offerDeltaText.textContent = `${config.i18n.aboveLabel} ${formatPeso(absPeso)} (+${absPct.toFixed(1)}%)`;
            offerGuidanceText.textContent = config.i18n.guidanceStrong;
            offerFloorRow.classList.add("d-none");
        } else {
            offerVerdictBox.classList.add("fs-verdict-fair");
            offerVerdictBadge.innerHTML = `<i class="bi bi-check-circle-fill me-1"></i>${config.i18n.verdictFair}`;
            offerDeltaText.textContent = `${sign}${formatPeso(absPeso)} (${sign}${absPct.toFixed(1)}% vs AVG)`;
            offerGuidanceText.textContent = config.i18n.guidanceFair;
            offerFloorRow.classList.add("d-none");
        }
    }

    async function runOfferCheck() {
        if (!config || !offerInput) return;
        const raw = offerInput.value.trim();
        const offerVal = parseFloat(raw);
        if (!raw || Number.isNaN(offerVal) || offerVal <= 0) {
            showOfferError(config.i18n.invalidOffer);
            return;
        }

        const evalRegion = offerRegionSelect ? offerRegionSelect.value : config.region;
        const evalTab = offerRegionSelect ? "region" : config.tab;

        const params = new URLSearchParams({
            cropId: String(config.cropId),
            tab: evalTab,
            region: evalRegion,
            city: config.city || "",
            offer: String(offerVal)
        });

        try {
            const resp = await fetch(`${config.evaluateUrl}?${params.toString()}`, {
                headers: { "Accept": "application/json" }
            });
            if (!resp.ok) throw new Error("Failed to evaluate offer");
            const data = await resp.json();
            renderEvaluation(data);
        } catch {
            showOfferError("Unable to evaluate offer right now. Please try again.");
        }
    }

    if (offerForm) {
        offerForm.addEventListener("submit", (e) => {
            e.preventDefault();
            runOfferCheck();
        });

        if (offerRegionSelect) {
            offerRegionSelect.addEventListener("change", () => {
                latestEvaluation = null;
                if (offerVerdictBox) offerVerdictBox.classList.add("d-none");
                if (offerInput && offerInput.value.trim()) {
                    runOfferCheck();
                } else if (offerBenchmarkBadge) {
                    offerBenchmarkBadge.textContent = `${config.i18n.benchmark || "Benchmark"}: ${offerRegionSelect.value}`;
                }
            });
        }

        // Auto-evaluate if URL already contained ?offer=...
        if (offerInput && offerInput.value.trim()) {
            runOfferCheck();
        }
    }

    // 3. Export Timestamped Price Summary Card (Zero-CDN HTML5 Canvas PNG)
    function drawRoundedRect(ctx, x, y, w, h, r) {
        ctx.beginPath();
        ctx.moveTo(x + r, y);
        ctx.arcTo(x + w, y, x + w, y + h, r);
        ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r);
        ctx.arcTo(x, y, x + w, y, r);
        ctx.closePath();
    }

    function exportPriceSummaryCard() {
        if (!config || !config.hasBenchmark) return;

        const width = 760;
        const hasOffer = Boolean(latestEvaluation && latestEvaluation.isValid);
        const hasSpread = Boolean(config.ncrSpread);
        const height = 430 + (hasSpread ? 92 : 0) + (hasOffer ? 135 : 0);

        const canvas = document.createElement("canvas");
        const scale = 2;
        canvas.width = width * scale;
        canvas.height = height * scale;

        const ctx = canvas.getContext("2d");
        if (!ctx) return;
        ctx.scale(scale, scale);

        const now = new Date();
        const timestamp = now.toLocaleString("en-PH", {
            year: "numeric",
            month: "short",
            day: "2-digit",
            hour: "2-digit",
            minute: "2-digit"
        });

        const selectedRegionBench = offerRegionSelect && config.regionBenchmarks
            ? config.regionBenchmarks[offerRegionSelect.value]
            : null;
        const benchLabel = hasOffer
            ? latestEvaluation.benchmarkLabel
            : (selectedRegionBench ? selectedRegionBench.label : config.benchmarkLabel);
        const benchMin = hasOffer
            ? latestEvaluation.benchmarkMin
            : (selectedRegionBench ? selectedRegionBench.min : config.benchmarkMin);
        const benchAvg = hasOffer
            ? latestEvaluation.benchmarkAvg
            : (selectedRegionBench ? selectedRegionBench.avg : config.benchmarkAvg);
        const benchMax = hasOffer
            ? latestEvaluation.benchmarkMax
            : (selectedRegionBench ? selectedRegionBench.max : config.benchmarkMax);
        const benchLogs = hasOffer
            ? latestEvaluation.benchmarkLogCount
            : (selectedRegionBench ? selectedRegionBench.logs : config.benchmarkLogs);

        // Card Background
        ctx.fillStyle = "#f6f8f7";
        ctx.fillRect(0, 0, width, height);

        // Top FarmSpect Green Header
        ctx.fillStyle = "#1b6b3a";
        ctx.fillRect(0, 0, width, 96);

        ctx.fillStyle = "#ffffff";
        ctx.font = "700 28px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText("FarmSpect", 34, 46);

        ctx.fillStyle = "#dcfce7";
        ctx.font = "500 14px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText("Agricultural Price Analytics · Verified Price Summary Card", 34, 72);

        ctx.fillStyle = "#ffffff";
        ctx.textAlign = "right";
        ctx.font = "600 14px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText(timestamp, width - 34, 52);
        ctx.textAlign = "left";

        // Crop & Scope Title
        let y = 134;
        ctx.fillStyle = "#0f172a";
        ctx.font = "700 26px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText(config.cropName || config.cropNameEn, 34, y);

        ctx.fillStyle = "#475569";
        ctx.font = "500 15px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText(`${benchLabel}  •  ${benchLogs} ${config.i18n.logsLabel || "verified logs"}`, 34, y + 26);

        // MIN / AVG / MAX KPI Boxes
        y += 50;
        const boxW = 218;
        const boxH = 104;
        const gap = 19;
        const kpis = [
            { label: config.i18n.minLabel || "Lowest (MIN)", value: formatPeso(benchMin), bg: "#ffffff", border: "#cbd5e1", valColor: "#0f172a" },
            { label: config.i18n.avgLabel || "Average (AVG)", value: formatPeso(benchAvg), bg: "#1b6b3a", border: "#1b6b3a", valColor: "#ffffff" },
            { label: config.i18n.maxLabel || "Highest (MAX)", value: formatPeso(benchMax), bg: "#ffffff", border: "#cbd5e1", valColor: "#0f172a" }
        ];

        kpis.forEach((k, idx) => {
            const x = 34 + idx * (boxW + gap);
            drawRoundedRect(ctx, x, y, boxW, boxH, 12);
            ctx.fillStyle = k.bg;
            ctx.fill();
            ctx.strokeStyle = k.border;
            ctx.lineWidth = 1.5;
            ctx.stroke();

            ctx.fillStyle = idx === 1 ? "#dcfce7" : "#64748b";
            ctx.font = "600 13px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(k.label, x + 16, y + 30);

            ctx.fillStyle = k.valColor;
            ctx.font = "700 28px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(k.value, x + 16, y + 68);

            ctx.fillStyle = idx === 1 ? "#bbf7d0" : "#94a3b8";
            ctx.font = "500 12px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText("per kg", x + 16, y + 88);
        });

        y += boxH + 22;

        // NCR Price Spread Band
        if (hasSpread) {
            const sp = config.ncrSpread;
            const spSign = sp.spreadPeso >= 0 ? "+" : "";
            drawRoundedRect(ctx, 34, y, width - 68, 72, 12);
            ctx.fillStyle = "#ffffff";
            ctx.fill();
            ctx.strokeStyle = "#d1fae5";
            ctx.lineWidth = 1.5;
            ctx.stroke();

            ctx.fillStyle = "#1b6b3a";
            ctx.font = "700 14px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(config.i18n.spreadTitle || "Farmgate-to-NCR Price Spread", 52, y + 28);

            ctx.fillStyle = "#334155";
            ctx.font = "500 14px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(`${sp.sourceRegion} AVG ${formatPeso(sp.localAvg)}  →  NCR AVG ${formatPeso(sp.ncrAvg)}`, 52, y + 52);

            ctx.textAlign = "right";
            ctx.fillStyle = "#15803d";
            ctx.font = "700 18px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(`${spSign}${formatPeso(sp.spreadPeso)} (${spSign}${Number(sp.spreadPercent).toFixed(1)}%)`, width - 52, y + 44);
            ctx.textAlign = "left";

            y += 92;
        }

        // Buyer Offer Evaluation Section
        if (hasOffer) {
            const ev = latestEvaluation;
            const theme = ev.verdictCode === "below"
                ? { bg: "#fef2f2", border: "#fca5a5", badge: "#dc2626", title: config.i18n.verdictBelow }
                : ev.verdictCode === "strong"
                    ? { bg: "#f0fdf4", border: "#86efac", badge: "#15803d", title: config.i18n.verdictStrong }
                    : { bg: "#fffbeb", border: "#fcd34d", badge: "#d97706", title: config.i18n.verdictFair };

            drawRoundedRect(ctx, 34, y, width - 68, 114, 12);
            ctx.fillStyle = theme.bg;
            ctx.fill();
            ctx.strokeStyle = theme.border;
            ctx.lineWidth = 1.5;
            ctx.stroke();

            ctx.fillStyle = "#334155";
            ctx.font = "600 13px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText("BUYER OFFER EVALUATION", 52, y + 28);

            ctx.fillStyle = "#0f172a";
            ctx.font = "700 24px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(`${formatPeso(ev.offerPrice)} / kg`, 52, y + 60);

            // Verdict badge pill
            drawRoundedRect(ctx, width - 234, y + 18, 182, 34, 17);
            ctx.fillStyle = theme.badge;
            ctx.fill();
            ctx.fillStyle = "#ffffff";
            ctx.textAlign = "center";
            ctx.font = "700 14px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(theme.title, width - 143, y + 40);
            ctx.textAlign = "left";

            const deltaSign = ev.diffFromAvgPeso >= 0 ? "+" : "-";
            const detailLine = ev.verdictCode === "below"
                ? `${config.i18n.deficitLabel}: ${formatPeso(Math.abs(ev.diffFromAvgPeso))} (${Math.abs(ev.diffFromAvgPercent).toFixed(1)}%)  •  ${config.i18n.fairFloorLabel}: ${formatPeso(ev.recommendedFairFloor)}/kg`
                : `Difference vs AVG: ${deltaSign}${formatPeso(Math.abs(ev.diffFromAvgPeso))} (${deltaSign}${Math.abs(ev.diffFromAvgPercent).toFixed(1)}%)`;

            ctx.fillStyle = "#334155";
            ctx.font = "500 13px system-ui, -apple-system, Segoe UI, sans-serif";
            ctx.fillText(detailLine, 52, y + 92);

            y += 134;
        }

        // Footer
        ctx.fillStyle = "#64748b";
        ctx.font = "500 12px system-ui, -apple-system, Segoe UI, sans-serif";
        ctx.fillText("Generated from live verified FarmSpect Luzon farmgate logs (outliers excluded).", 34, height - 24);

        // Trigger download
        const slugCrop = (config.cropNameEn || "crop").toLowerCase().replace(/[^a-z0-9]+/g, "-");
        const slugDate = now.toISOString().slice(0, 16).replace(/[:T]/g, "-");
        const link = document.createElement("a");
        link.download = `FarmSpect-${slugCrop}-${slugDate}.png`;
        link.href = canvas.toDataURL("image/png");
        link.click();

        if (exportStatusText) {
            exportStatusText.textContent = config.i18n.exportReady || "Card downloaded!";
            exportStatusText.classList.remove("d-none");
            setTimeout(() => exportStatusText.classList.add("d-none"), 3500);
        }
    }

    if (exportBtn) {
        exportBtn.addEventListener("click", exportPriceSummaryCard);
    }
})();
