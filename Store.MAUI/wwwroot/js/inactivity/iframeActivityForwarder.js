// For pages loaded inside an iframe (same-origin).
// Sends a debounced postMessage to parent to signal user activity.
(function () {
    if (!window.parent || window.parent === window) return;

    const EVENTS = [
        "mousemove","mousedown","mouseup","click","keydown",
        "scroll","touchstart","wheel","focus","visibilitychange"
    ];
    const DEBOUNCE_MS = 250;
    let t;

    function debounce(fn, wait) {
        return (...args) => {
            clearTimeout(t);
            t = setTimeout(() => fn.apply(null, args), wait);
        };
    }

    const notify = debounce(() => {
        try {
            window.parent.postMessage({ type: "iframe-activity" }, window.location.origin);
        } catch { /* no-op */ }
    }, DEBOUNCE_MS);

    EVENTS.forEach(evt => {
        const target = (evt === "visibilitychange") ? document : window;
        target.addEventListener(evt, notify, { passive: true });
    });
})();