/**
 * JS activity event source used by the .NET inactivity service via JS interop.
 * Listens to DOM events, debounces them and notifies the provided .NET reference.
 *
 * Exports:
 *  - init(dotnetRef, events, debounceMs)
 *  - start()
 *  - stop()
 *  - dispose()
 */
let _dotnetRef = null;
let _events = [];
let _debounceMs = 200;
let _running = false;

const _listeners = new Map();

/**
 * Create a debounced version of a function.
 * @param {Function} fn - The function to debounce.
 * @param {number} wait - Debounce delay in milliseconds.
 * @returns {Function} Debounced function.
 */
function debounce(fn, wait) {
    let t;
    return (...args) => {
        clearTimeout(t);
        t = setTimeout(() => fn.apply(null, args), wait);
    };
}

/**
 * Notify the .NET reference that activity occurred.
 * Uses invokeMethodAsync('OnJsActivity') if a .NET reference is available.
 * Errors are swallowed to avoid uncaught promise rejections.
 * @private
 */
function notify() {
    if (_dotnetRef) {
        _dotnetRef.invokeMethodAsync('OnJsActivity').catch(() => {});
    }
}

/**
 * Initialize the JS activity event source.
 * @param {object} dotnetRef - DotNetObjectReference passed from .NET (used to call OnJsActivity).
 * @param {string[]} events - Array of DOM event names to listen for (e.g. ['mousemove','keydown']).
 * @param {number} debounceMs - Debounce interval in milliseconds for notifications.
 */
export function init(dotnetRef, events, debounceMs) {
    _dotnetRef = dotnetRef;
    _events = Array.isArray(events) ? events : [];
    _debounceMs = typeof debounceMs === 'number' ? debounceMs : 200;

    // Prepare listeners
    const handler = debounce(notify, _debounceMs);

    _events.forEach(evt => {
        // Create and store bound handlers per event
        const bound = evt === 'visibilitychange'
            ? () => handler()
            : handler;

        _listeners.set(evt, bound);
    });
}

/**
 * Start listening to the configured DOM events and begin emitting activity notifications.
 * No-op if already running or not initialized.
 */
export function start() {
    if (_running || !_dotnetRef) return;
    _listeners.forEach((handler, evt) => {
        const target = evt === 'visibilitychange' ? document : window;
        target.addEventListener(evt, handler, {passive: true});
    });
    _running = true;
}

/**
 * Stop listening to DOM events. Safe to call even if not running.
 */
export function stop() {
    if (!_running) return;
    _listeners.forEach((handler, evt) => {
        const target = evt === 'visibilitychange' ? document : window;
        target.removeEventListener(evt, handler);
    });
    _running = false;
}

/**
 * Dispose the event source, stop listeners, clear internal state and release the .NET reference.
 */
export function dispose() {
    stop();
    _listeners.clear();
    _dotnetRef = null;
}

window.addEventListener("message", e => {
    if (e.origin !== window.location.origin) return;
    const data = e.data;
    if (data && data.type === "iframe-activity") {
        console.log("iframe activity logged");
        notify();
    }
});
