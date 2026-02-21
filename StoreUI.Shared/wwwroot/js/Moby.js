// Moby.js (shared: WASM + MAUI)
(() => {
    let _dotNetHelper = null;

    // hybrid detection to tune throttles
    const isHybrid =
        !!window.BlazorWebView ||
        !!(window.chrome && window.chrome.webview) ||
        typeof window.webkit !== "undefined";
    const isMobile = /iPhone|iPad|iPod|Android/i.test(navigator.userAgent);

    // Public setter (called from C#)
    window.setDotNetHelper = function (helper) {
        _dotNetHelper = helper || null;
        window.__dotNetHelper = _dotNetHelper; // stable global
        console.log("[Moby] setDotNetHelper:", !!_dotNetHelper);
        return true;
    };

    // Throttle
    const throttle = (fn, ms) => {
        let inThrottle = false;
        return (...args) => {
            if (inThrottle) return;
            inThrottle = true;
            try { fn(...args); } finally { setTimeout(() => (inThrottle = false), ms); }
        };
    };
    const throttleTime = isMobile || isHybrid ? 100 : 50;

    // Perf stats
    const stats = { count: 0, totalTime: 0, maxTime: 0, lastProcessed: Date.now() };

    function getHelper() { return _dotNetHelper || window.__dotNetHelper || null; }

    function invokeMethodSafely(methodName, ...args) {
        const helper = getHelper();
        if (!helper) {
            if (!invokeMethodSafely._warned) invokeMethodSafely._warned = new Set();
            if (!invokeMethodSafely._warned.has(methodName)) {
                console.error(`Cannot invoke ${methodName}: dotNetHelper is not set`);
                invokeMethodSafely._warned.add(methodName);
            }
            return;
        }
        try {
            helper.invokeMethodAsync(methodName, ...args);
        } catch (err) {
            console.error(`Error invoking ${methodName}:`, err);
            if (methodName === "CloseDismiss" || methodName === "OrderSummaryContinue") {
                setTimeout(() => {
                    try {
                        const again = getHelper();
                        again && again.invokeMethodAsync(methodName, ...args);
                    } catch (retryErr) {
                        console.error(`Retry failed for ${methodName}:`, retryErr);
                    }
                }, 500);
            }
        }
    }

    function handleMessageInternal(event) {
        const data = event && event.data;
        if (!data) return;

        // Support both {Type,Action,Data} and {type,action,data}
        const Type = data.Type ?? data.type;
        const Action = data.Action ?? data.action;
        const Data = data.Data ?? data.data;

        if (Type === "ButtonEvent") {
            if (Data === "PAYMENT_PROCESS_CANCEL") {
                invokeMethodSafely("CloseDismiss");
            } else if (Data === "ORDER_SUMMARY_CONTINUE") {
                invokeMethodSafely("OrderSummaryContinue");
            }
        } else if (Type === "Moby" && Action === "INIT") {
            invokeMethodSafely("ScanDevice");
        } else if (Type === "MobyTransactionID" && Action === "TRANSACTION_BROADCAST") {
            invokeMethodSafely("OnReceiveBatchPaymentId", Data?.transactionBatchId);
        } else if (Type === "PrintEvent") {
            invokeMethodSafely("OnReceivePrintReceiptCommand", Data);
        } else if (Type === "downloadFileURL") {
            // MAUI terminals use this to send a URL back to .NET
            invokeMethodSafely("OnReceiveDownloadReceiptCommand", Data);
        }
    }

    const onMessage = throttle((event) => {
        if (window.recordInteraction) {
            try { window.recordInteraction("message_received"); } catch { }
        }
        const t0 = performance.now();
        try { handleMessageInternal(event); } catch (e) { console.error("[Moby] handler error:", e); }
        const dt = performance.now() - t0;
        stats.count++; stats.totalTime += dt; stats.maxTime = Math.max(stats.maxTime, dt); stats.lastProcessed = Date.now();
        if (dt > 50) console.warn(`[Moby] Slow message processing: ${dt.toFixed(1)}ms`);
    }, throttleTime);

    window.addEventListener("message", onMessage, { passive: true });

    // Send message to the explicit payment iframe
    window.sendMessage = function (payload) {
        try {
            const iframe = document.getElementById("paymentIframe");
            if (!iframe || !iframe.contentWindow) return false;
            // Keep the canonical shape {Type, Action, Data}
            const msg = {
                Type: payload.Type ?? payload.type ?? payload.typeName ?? "Moby",
                Action: payload.Action ?? payload.action ?? payload.ActionName ?? "",
                Data: payload.Data ?? payload.data ?? payload.payload ?? ""
            };
            iframe.contentWindow.postMessage(msg, "*");
            return true;
        } catch (e) {
            console.error("[Moby] sendMessage error:", e);
            return false;
        }
    };

    window.getMessageProcessingStats = () => ({
        ...stats,
        avgProcessingTime: stats.count ? stats.totalTime / stats.count : 0
    });

    // Nice-to-haves on hybrid
    window.addEventListener("DOMContentLoaded", () => {
        try { window.applySlowCpuOptimizations && window.applySlowCpuOptimizations(); } catch { }
        try { window.applyPassiveEventListeners && window.applyPassiveEventListeners(); } catch { }
    });
})();
