// IframeEvent.js (shared: WASM + MAUI; cross-origin safe, idempotent, leak-free)
(() => {
    let dotNetReference = null;
    let preloadedIframes = {};
    let debounceTimers = {};
    let perfMonitorEnabled = false;

    // Hybrid (MAUI) detection
    const isHybrid =
        !!window.BlazorWebView ||                      // MAUI (cross-platform)
        !!(window.chrome && window.chrome.webview) ||  // Windows WebView2
        typeof window.webkit !== "undefined";          // iOS WKWebView-ish

    // Keep per-iframe handlers so removeEventListener works
    const HANDLERS_KEY = "__pm_iframe_handlers__";

    const debounce = (fn, wait, id) => (...args) => {
        if (debounceTimers[id]) clearTimeout(debounceTimers[id]);
        debounceTimers[id] = setTimeout(() => {
            try { fn.apply(null, args); } finally { delete debounceTimers[id]; }
        }, wait);
    };

    // ---------- Resource warming ----------
    function warmOriginForUrl(u) {
        try {
            const url = new URL(u);
            const o = url.origin;

            const pre = document.createElement("link");
            pre.rel = "preconnect";
            pre.href = o;
            pre.crossOrigin = "anonymous";
            document.head.appendChild(pre);

            const dns = document.createElement("link");
            dns.rel = "dns-prefetch";
            dns.href = "//" + url.host;
            document.head.appendChild(dns);
        } catch { /* no-op */ }
    }
    window.warmOriginForUrl = warmOriginForUrl;

    // ---------- Preload helpers ----------
    window.preloadIframeContent = (url, id) => {
        if (preloadedIframes[id]) return true;

        if (window.initPerformanceMonitoring && !perfMonitorEnabled) {
            try { window.initPerformanceMonitoring(); perfMonitorEnabled = true; } catch { }
        }

        warmOriginForUrl(url);

        const preloader = document.createElement("iframe");
        preloader.style.display = "none";
        preloader.loading = "lazy";
        preloader.fetchPriority = "low";
        preloader.id = `preloader-${id}`;

        preloadedIframes[id] = preloader;
        document.body.appendChild(preloader);

        // a tiny delay avoids synchronous layout in some webviews
        setTimeout(() => { try { preloader.src = url; } catch { } }, isHybrid ? 100 : 50);
        return true;
    };

    window.usePreloadedIframe = (id, targetId) => {
        const preloader = preloadedIframes[id];
        const target = document.getElementById(targetId);
        if (!preloader || !target) return false;

        try { target.src = preloader.src; } catch (e) { console.error(e); }

        setTimeout(() => {
            try { preloader.parentNode && preloader.parentNode.removeChild(preloader); } catch { }
            delete preloadedIframes[id];
        }, isHybrid ? 1500 : 800);

        return true;
    };

    // ---------- Rendering tweaks (no contentWindow access) ----------
    window.optimizeIframeRendering = (iframeId) => {
        const iframe = document.getElementById(iframeId);
        if (!iframe) return false;

        const step1 = () => {
            iframe.style.transform = "translate3d(0,0,0)";
            iframe.style.backfaceVisibility = "hidden";
            setTimeout(step2, isHybrid ? 30 : 0);
        };
        const step2 = () => {
            iframe.style.contain = "content";
            setTimeout(step3, isHybrid ? 30 : 0);
        };
        const step3 = () => {
            iframe.style.willChange = "transform";
            // in some hybrid views this reduces flashing on first paint
            iframe.style.position = "absolute";
            iframe.style.top = "0"; iframe.style.left = "0";
            iframe.style.width = "100%"; iframe.style.height = "100%";

            try { window.recordLoadComplete && window.recordLoadComplete(); } catch { }
        };

        (isHybrid ? setTimeout : requestAnimationFrame)(step1, 0);
        return true;
    };

    // ---------- Register events ----------
    window.registerIframeEvents = (iframeId, helper) => {
        const iframe = document.getElementById(iframeId);
        if (!iframe) { console.error("Iframe not found:", iframeId); return; }

        dotNetReference = helper;

        // Remove old handlers if present
        if (iframe[HANDLERS_KEY]) {
            const { onLoad, onError } = iframe[HANDLERS_KEY];
            try { iframe.removeEventListener("load", onLoad); } catch { }
            try { iframe.removeEventListener("error", onError); } catch { }
            iframe[HANDLERS_KEY] = null;
        }

        const onLoad = debounce(() => {
            try { window.optimizeIframeRendering(iframeId); } catch { }
            setTimeout(() => {
                try { dotNetReference?.invokeMethodAsync("OnIframeLoaded"); } catch (e) { console.warn(e); }
            }, isHybrid ? 120 : 50);
        }, isHybrid ? 160 : 100, `iframe-load-${iframeId}`);

        const onError = (err) => {
            console.error("Iframe error:", err);
            try { dotNetReference?.invokeMethodAsync("OnIframeError"); } catch (e) { console.warn(e); }
        };

        iframe.addEventListener("load", onLoad);
        iframe.addEventListener("error", onError);
        iframe[HANDLERS_KEY] = { onLoad, onError };

        // Optional slow-CPU cosmetic tweak
        try {
            if (window.applySlowCpuOptimizations && window.applySlowCpuOptimizations()) {
                iframe.style.imageRendering = "optimizeSpeed";
                iframe.style.visibility = "hidden";
                setTimeout(() => { iframe.style.visibility = "visible"; }, isHybrid ? 150 : 100);
            }
        } catch { }
        return true;
    };

    // ---------- Dispose ----------
    window.disposeIframeEvents = (iframeId) => {
        const iframe = document.getElementById(iframeId);
        if (iframe && iframe[HANDLERS_KEY]) {
            const { onLoad, onError } = iframe[HANDLERS_KEY];
            try { iframe.removeEventListener("load", onLoad); } catch { }
            try { iframe.removeEventListener("error", onError); } catch { }
            iframe[HANDLERS_KEY] = null;
        }

        // Cancel pending debounces
        for (const id in debounceTimers) clearTimeout(debounceTimers[id]);
        debounceTimers = {};

        // DO NOT dispose DotNetObjectReference here; Blazor owns lifetime.
        dotNetReference = null;

        // Remove any hidden preloaders
        for (const id in preloadedIframes) {
            try {
                const el = preloadedIframes[id];
                el && el.parentNode && el.parentNode.removeChild(el);
            } catch { }
        }
        preloadedIframes = {};
        return true;
    };

    window.setDocumentTitle = (title) => { try { document.title = title; } catch { } };
})();
