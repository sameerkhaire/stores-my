// payment-overlay.js — persistent payment iframe overlay (no re-parenting)s
(function () {
    const state = {
        overlay: null,
        iframe: null,
        url: null,          // the current iframe src we manage (may include _cb)
        bound: false,
        helper: null,
        spinner: null,
        hostEl: null,       // dialog content element we "follow"
        ro: null,           // ResizeObserver
        hostRect: null,
        pendingUrl: null,   // queued url to apply when overlay hides
        log: true
    };

    const IFRAME_ID = "paymentIframe";
    const OVERLAY_ID = "paymentOverlay";

    function log(...args) { if (state.log) console.log("[overlay]", ...args); }

    // ---- Utilities ----------------------------------------------------------

    // Preconnect helper (safe if already defined elsewhere)
    if (!window.warmOriginForUrl) {
        window.warmOriginForUrl = function (u) {
            try {
                const url = new URL(u, window.location.href);
                const origin = url.origin;

                const pre = document.createElement("link");
                pre.rel = "preconnect";
                pre.href = origin;
                pre.crossOrigin = "anonymous";
                document.head.appendChild(pre);

                const dns = document.createElement("link");
                dns.rel = "dns-prefetch";
                dns.href = "//" + url.host;
                document.head.appendChild(dns);
            } catch { /* noop */ }
        };
    }

    function normalizeUrlNoCb(u) {
        try {
            const x = new URL(u, window.location.href);
            x.searchParams.delete("_cb");
            return x.toString();
        } catch { return u || ""; }
    }

    function withCacheBust(u) {
        try {
            const x = new URL(u, window.location.href);
            x.searchParams.set("_cb", Date.now().toString());
            return x.toString();
        } catch { return u; }
    }

    function isVisible() {
        return !!(state.overlay && state.overlay.style.display !== "none");
    }

    // ---- DOM creation & positioning ----------------------------------------

    function ensureOverlay() {
        if (state.overlay) return state.overlay;

        const overlay = document.createElement("div");
        overlay.id = OVERLAY_ID;
        overlay.style.cssText = [
            "position:fixed",
            "left:0", "top:0",
            "width:100vw", "height:100vh",
            "z-index:1500",
            "background:rgba(0,0,0,.35)",
            "display:none",
            "overscroll-behavior:contain",
            "contain:content"
        ].join(";");

        const frame = document.createElement("iframe");
        frame.id = IFRAME_ID;
        frame.allow = "payment; fullscreen";
        frame.setAttribute(
            "sandbox",
            "allow-scripts allow-same-origin allow-forms allow-popups allow-modals allow-top-navigation-by-user-activation allow-downloads"
        );

        frame.style.cssText = "width:100%;height:100%;border:0;display:block;background:#fff;";

        const spinner = document.createElement("div");
        spinner.id = "paymentOverlaySpinner";
        spinner.style.cssText = [
            "position:absolute", "inset:0",
            "display:none",                         // hidden by default
            "align-items:center", "justify-content:center",
            "z-index:1",                            // above iframe (z=0)
            "pointer-events:auto"                   // don't block clicks if shown
        ].join(";");
        spinner.innerHTML = `
  <div style="
    width:48px;height:48px;border-radius:50%;
    border:4px solid rgba(0,0,0,.15);
    border-top-color: rgba(0,0,0,.55);
    animation: spin 0.8s linear infinite;">
  </div>
  <style>@keyframes spin{to{transform:rotate(360deg)}}</style>
`;

        overlay.appendChild(frame);
        overlay.appendChild(spinner);
        document.body.appendChild(overlay);

        state.overlay = overlay;
        state.iframe = frame;
        state.spinner = spinner;
        log("ensureOverlay -> created on <body>");
        return overlay;
    }
    function setUrlOnce(fullUrl) {
        ensureOverlay();
        if (!state.url) {
            state.url = fullUrl;
            window.warmOriginForUrl(fullUrl);
            setTimeout(() => {
                state.iframe.src = fullUrl;
                log("setUrlOnce -> src set", fullUrl);
            }, 10);
        } else {
            log("setUrlOnce -> already set, ignored");
        }
    }

    function placeOverlayOver(rect) {
        ensureOverlay();
        if (!rect) {
            // full viewport (we’ll stay hidden unless show() is called)
            Object.assign(state.overlay.style, {
                left: "0px", top: "0px",
                width: "100vw", height: "100vh"
            });
            return;
        }
        Object.assign(state.overlay.style, {
            left: rect.left + "px",
            top: rect.top + "px",
            width: rect.width + "px",
            height: rect.height + "px"
        });
    }

    function computeHostRect() {
        if (!state.hostEl) return null;
        const r = state.hostEl.getBoundingClientRect();
        // clamp to viewport to be safe
        const vw = document.documentElement.clientWidth;
        const vh = document.documentElement.clientHeight;
        return {
            left: Math.max(0, Math.min(r.left, vw)),
            top: Math.max(0, Math.min(r.top, vh)),
            width: Math.max(0, Math.min(r.width, vw)),
            height: Math.max(0, Math.min(r.height, vh))
        };
    }

    function onScrollOrResize() {
        const rect = computeHostRect();
        state.hostRect = rect;
        placeOverlayOver(rect);
    }

    function startObservingHost() {
        if (!state.hostEl) return;
        if (state.ro) stopObservingHost();

        state.ro = new ResizeObserver(() => {
            const rect = computeHostRect();
            state.hostRect = rect;
            placeOverlayOver(rect);
            log("host resize -> overlay positioned", rect);
        });
        state.ro.observe(state.hostEl);

        window.addEventListener("scroll", onScrollOrResize, true);
        window.addEventListener("resize", onScrollOrResize, true);

        // initial position
        const rect = computeHostRect();
        state.hostRect = rect;
        placeOverlayOver(rect);
        log("observe start -> overlay positioned", rect);
    }

    function stopObservingHost() {
        if (state.ro) { try { state.ro.disconnect(); } catch { } }
        state.ro = null;
        window.removeEventListener("scroll", onScrollOrResize, true);
        window.removeEventListener("resize", onScrollOrResize, true);
    }

    // ---- Public API ---------------------------------------------------------

    window.paymentOverlay = {

        showSpinner(dim = true) {
            try {
                ensureOverlay();
                if (dim) {
                    // dim the whole overlay while loading
                    state.overlay.style.background = "rgba(0,0,0,0.35)";
                }
                // block clicks to iframe while loading
                if (state.iframe) state.iframe.style.pointerEvents = "none";

                if (state.spinner) {
                    state.spinner.style.display = "flex"; // center it
                }
                return true;
            } catch (e) { console.error(e); return false; }
        },

        hideSpinner() {
            try {
                // restore transparent (or your default) background
                state.overlay && (state.overlay.style.background = "transparent");
                // allow iframe interactions again
                if (state.iframe) state.iframe.style.pointerEvents = "auto";

                if (state.spinner) {
                    state.spinner.style.display = "none";
                }
                return true;
            } catch (e) { console.error(e); return false; }
        },

        /** Turn logs on/off at runtime (optional). */
        setLog(enabled) { state.log = !!enabled; },

        /** Initialize with final plugin URL (call once from Home). */
        init(fullUrl) {
            try {
                ensureOverlay();
                setUrlOnce(fullUrl);
                log("init -> ok");
                return true;
            } catch (e) {
                console.error("[overlay] init failed:", e);
                return false;
            }
        },

        /**
         * Point the overlay at a host element ID (inside the dialog),
         * but DO NOT reparent the iframe. We only track the rect.
         */
        setHost(hostId) {
            try {
                ensureOverlay();
                const el = document.getElementById(hostId);
                if (!el) { log("setHost -> not found:", hostId); return false; }
                state.hostEl = el;
                startObservingHost();
                log("setHost -> observing", hostId);
                return true;
            } catch (e) {
                console.error("[overlay] setHost failed:", e);
                return false;
            }
        },

        /** Unhook from host (call when dialog is closing). */
        clearHost() {
            try {
                stopObservingHost();
                state.hostEl = null;
                // park overlay offscreen & hidden
                if (state.overlay) state.overlay.style.display = "none";
                placeOverlayOver(null); // reset to viewport (not visible yet)
                log("clearHost");
                return true;
            } catch (e) {
                console.error("[overlay] clearHost failed:", e);
                return false;
            }
        },

        /** Wire .NET callbacks (guarantee iframe exists first). */
        bind(dotNetRef) {
            try {
                ensureOverlay();
                state.helper = dotNetRef || null;

                if (window.setDotNetHelper) window.setDotNetHelper(dotNetRef);
                if (window.registerIframeEvents) {
                    // registers load/error & posts back to .NET (OnIframeLoaded/OnIframeError)
                    window.registerIframeEvents(IFRAME_ID, dotNetRef);
                }
                state.bound = true;
                log("bind -> ok");
                return true;
            } catch (e) {
                console.error("[overlay] bind failed:", e);
                return false;
            }
        },

        /** Show without reloading (and nudge .NET to clear its spinner). */
        show() {
            try {
                ensureOverlay();
                if (state.hostEl) {
                    // ensure position sync
                    const rect = computeHostRect();
                    state.hostRect = rect;
                    placeOverlayOver(rect);
                } else {
                    placeOverlayOver(null);
                }
                state.overlay.style.display = "block";
                state.overlay.style.transform = "translateZ(0)";
                log("show");

                if (state.helper && typeof state.helper.invokeMethodAsync === "function") {
                    try { state.helper.invokeMethodAsync("OnIframeLoaded"); } catch { }
                }
                return true;
            } catch (e) {
                console.error("[overlay] show failed:", e);
                return false;
            }
        },

        /** Hide (keep iframe alive on body). Apply any queued URL while hidden. */
        hide() {
            try {
                if (state.overlay) state.overlay.style.display = "none";

                // apply queued url (if any) while hidden
                if (state.pendingUrl &&
                    normalizeUrlNoCb(state.pendingUrl) !== normalizeUrlNoCb(state.url || "")) {
                    log("applying queued url while hidden");
                    state.url = state.pendingUrl;
                    state.pendingUrl = null;
                    if (window.warmOriginForUrl) window.warmOriginForUrl(state.url);
                    setTimeout(() => { state.iframe.src = state.url; }, 10);
                }

                log("hide");
                return true;
            } catch (e) {
                console.error("[overlay] hide failed:", e);
                return false;
            }
        },

        /** Send "RefreshPaymentProcess" to the preloaded iframe with fresh tokens. */
        refreshPaymentProcess(userToken, configToken) {
            try {
                const iframe = document.getElementById("paymentIframe");
                if (!iframe || !iframe.contentWindow) {
                    console.warn("[overlay] refreshPaymentProcess -> iframe not ready");
                    return false;
                }

                const msg = {
                    Type: "Application",
                    Action: "RefreshPaymentProcess",
                    Data: "PaymentProcess",
                    ConfigToken: configToken,
                    UserToken: userToken
                };

                iframe.contentWindow.postMessage(msg, "*");
                if (typeof console !== "undefined") {
                    console.log("[overlay] refreshPaymentProcess -> postMessage sent");
                }
                return true;
            } catch (e) {
                console.error("[overlay] refreshPaymentProcess failed:", e);
                return false;
            }
        },

        /** Full teardown (rare: logout/tenant switch). */
        dispose() {
            try {
                stopObservingHost();
                if (window.disposeIframeEvents) window.disposeIframeEvents(IFRAME_ID);
                if (state.overlay && state.overlay.parentNode) {
                    state.overlay.parentNode.removeChild(state.overlay);
                }
                state.overlay = null;
                state.iframe = null;
                state.url = null;
                state.pendingUrl = null;
                state.bound = false;
                state.helper = null;
                state.hostEl = null;
                log("dispose");
                return true;
            } catch (e) {
                console.error("[overlay] dispose failed:", e);
                return false;
            }
        },
    };

})();
