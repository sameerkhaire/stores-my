const KEY = "inactivity:lastActivityUtc";
let dotnetRef = null;

function nowIso() {
    return new Date().toISOString();
}

export function initInactivitySync(ref) {
    dotnetRef = ref;
    window.addEventListener("storage", onStorage, false);
}

function onStorage(e) {
    if (e.key === KEY && e.newValue && dotnetRef) {
        dotnetRef.invokeMethodAsync("OnExternalActivity", e.newValue);
    }
}

export function broadcastActivity() {
    try {
        localStorage.setItem(KEY, nowIso());
    } catch { 
        /* quota or private mode */
    }
}

export function disposeInactivitySync() {
    window.removeEventListener("storage", onStorage, false);
    dotnetRef = null;
}