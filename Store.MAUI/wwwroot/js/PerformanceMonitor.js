// Performance Monitor for Payment Plugin - MAUI Version
let perfMetrics = {
    renderStart: 0,
    renderComplete: 0,
    loadStart: 0,
    loadComplete: 0,
    interactionEvents: [],
    frameRates: [],
    lastFrameTime: 0,
    deviceInfo: {
        platform: navigator.platform,
        userAgent: navigator.userAgent,
        isMobile: /Android|iPhone|iPad|iPod/i.test(navigator.userAgent)
    }
};

// Initialize performance monitoring
window.initPerformanceMonitoring = () => {
    perfMetrics.renderStart = performance.now();
    perfMetrics.loadStart = Date.now();
    
    // Monitor frame rate less aggressively on mobile
    if (perfMetrics.deviceInfo.isMobile) {
        // Use less frequent sampling for mobile devices
        setInterval(() => {
            const now = performance.now();
            if (perfMetrics.lastFrameTime > 0) {
                const delta = now - perfMetrics.lastFrameTime;
                const fps = 1000 / delta;
                
                // Only keep the last 30 samples for mobile
                if (perfMetrics.frameRates.length > 30) {
                    perfMetrics.frameRates.shift();
                }
                
                perfMetrics.frameRates.push(fps);
            }
            perfMetrics.lastFrameTime = now;
        }, 500); // Sample every 500ms instead of every frame
    } else {
        // Use requestAnimationFrame for desktop
        window.requestAnimationFrame(monitorFrameRate);
    }
    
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
    
    // Keep only the last 50 events
    if (perfMetrics.interactionEvents.length > 50) {
        perfMetrics.interactionEvents.shift();
    }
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
        frameRates: perfMetrics.frameRates,
        deviceInfo: perfMetrics.deviceInfo
    };
};

// MAUI-specific optimizations for slow devices
window.applySlowCpuOptimizations = () => {
    // More aggressive optimization detection for MAUI
    
    // Detect if we're running on a known slow device
    const isSlowDevice = /iPhone|iPad|iPod/.test(navigator.userAgent) && 
                         (/iPhone OS ([1-9]|10|11)_/.test(navigator.userAgent) || // Older iOS
                          /iPad; CPU OS ([1-9]|10|11)_/.test(navigator.userAgent)); // Older iPad
    
    // Also detect Android devices that might be slow
    const isSlowAndroid = /Android [1-7]\./.test(navigator.userAgent);
    
    // Run a simple benchmark
    const benchmarkStart = performance.now();
    let counter = 0;
    // Use a smaller loop for mobile
    const iterations = perfMetrics.deviceInfo.isMobile ? 500000 : 1000000;
    
    for (let i = 0; i < iterations; i++) {
        counter++;
    }
    
    const benchmarkTime = performance.now() - benchmarkStart;
    
    // Threshold is higher for mobile (more permissive)
    const threshold = perfMetrics.deviceInfo.isMobile ? 100 : 50;
    const needsOptimization = benchmarkTime > threshold || isSlowDevice || isSlowAndroid;
    
    if (needsOptimization) {
        console.log('Applying MAUI-specific optimizations for slow CPU');
        
        // Apply more aggressive visual optimizations
        document.documentElement.classList.add('low-performance-device');
        
        // Reduce animation timings globally
        const styleEl = document.createElement('style');
        styleEl.innerHTML = `
            * {
                animation-duration: 0.001s !important;
                transition-duration: 0.001s !important;
            }
            
            .mud-dialog {
                animation: none !important;
                transition: none !important;
            }
            
            iframe {
                image-rendering: optimizeSpeed;
            }
        `;
        document.head.appendChild(styleEl);
        
        return true;
    }
    
    return false;
};

// MAUI-specific: Function to optimize scroll performance
window.optimizeScrolling = () => {
    // Find scrollable containers
    const scrollContainers = Array.from(document.querySelectorAll('.mud-dialog-content, .iframe-container'));
    
    // Apply optimizations to each container
    scrollContainers.forEach(container => {
        // Use passive event listeners
        const originalAddEventListener = container.addEventListener;
        container.addEventListener = function(type, listener, options) {
            let newOptions = options;
            if (type === 'scroll' || type === 'touchmove') {
                if (typeof options === 'boolean' || options === undefined) {
                    newOptions = { passive: true };
                } else if (typeof options === 'object') {
                    newOptions = { ...options, passive: true };
                }
            }
            return originalAddEventListener.call(this, type, listener, newOptions);
        };
        
        // Add style optimizations
        container.style.webkitOverflowScrolling = 'touch';
        container.style.overscrollBehavior = 'contain';
    });
    
    return true;
};

// Initialize on page load
window.addEventListener('DOMContentLoaded', () => {
    // Apply CPU-specific optimizations
    window.applySlowCpuOptimizations();
    
    // Optimize scrolling behavior
    window.optimizeScrolling();
});