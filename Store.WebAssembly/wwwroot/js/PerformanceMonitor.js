// Performance Monitor for Payment Plugin
let perfMetrics = {
    renderStart: 0,
    renderComplete: 0,
    loadStart: 0,
    loadComplete: 0,
    interactionEvents: [],
    frameRates: [],
    lastFrameTime: 0
};

// Initialize performance monitoring
window.initPerformanceMonitoring = () => {
    perfMetrics.renderStart = performance.now();
    perfMetrics.loadStart = Date.now();
    
    // Monitor frame rate
    window.requestAnimationFrame(monitorFrameRate);
    
    return true;
};

// Track frame rates to identify performance issues
function monitorFrameRate(timestamp) {
    if (perfMetrics.lastFrameTime > 0) {
        const delta = timestamp - perfMetrics.lastFrameTime;
        const fps = 1000 / delta;
        
        // Only keep the last 60 samples
        if (perfMetrics.frameRates.length > 60) {
            perfMetrics.frameRates.shift();
        }
        
        perfMetrics.frameRates.push(fps);
    }
    
    perfMetrics.lastFrameTime = timestamp;
    window.requestAnimationFrame(monitorFrameRate);
}

// Record interaction timing
window.recordInteraction = (eventName) => {
    perfMetrics.interactionEvents.push({
        event: eventName,
        time: performance.now()
    });
};

// Record when loading completes
window.recordLoadComplete = () => {
    perfMetrics.loadComplete = Date.now();
    perfMetrics.renderComplete = performance.now();
    console.log(`Payment plugin load time: ${perfMetrics.loadComplete - perfMetrics.loadStart}ms`);
};

// Get current performance metrics
window.getPerformanceMetrics = () => {
    // Calculate average FPS
    const avgFps = perfMetrics.frameRates.length > 0 ? 
        perfMetrics.frameRates.reduce((sum, fps) => sum + fps, 0) / perfMetrics.frameRates.length : 
        0;
    
    return {
        loadTime: perfMetrics.loadComplete - perfMetrics.loadStart,
        renderTime: perfMetrics.renderComplete - perfMetrics.renderStart,
        averageFps: avgFps.toFixed(1),
        events: perfMetrics.interactionEvents,
        frameRates: perfMetrics.frameRates
    };
};

// Apply performance optimizations specifically for slow CPU scenarios
window.applySlowCpuOptimizations = () => {
    // Detect if we're running on a slow CPU by measuring a simple benchmark
    const benchmarkStart = performance.now();
    let counter = 0;
    for (let i = 0; i < 1000000; i++) {
        counter++;
    }
    const benchmarkTime = performance.now() - benchmarkStart;
    
    // If benchmark took too long, apply more aggressive optimizations
    const needsOptimization = benchmarkTime > 50;
    
    if (needsOptimization) {
        console.log('Applying aggressive optimizations for slow CPU');
        return true;
    }
    
    return false;
};