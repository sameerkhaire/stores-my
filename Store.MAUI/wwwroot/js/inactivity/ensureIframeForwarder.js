(function(){
    function install(iframe){
        if(!iframe || !iframe.contentWindow) return;
        try{
            const win = iframe.contentWindow;
            if(!win.document || win.__iframeActivityForwarderInstalled) return;

            // Same‑origin check (throws if cross origin)
            void win.document.domain;

            const doc = win.document;
            const existing = doc.querySelector('script[data-activity-forwarder]');
            if (existing){
                win.__iframeActivityForwarderInstalled = true;
                return;
            }

            const s = doc.createElement('script');
            s.src = '/js/inactivity/iframeActivityForwarder.js';
            s.setAttribute('data-activity-forwarder','1');
            s.onload = () => { win.__iframeActivityForwarderInstalled = true; };
            doc.head.appendChild(s);
        }catch(_){}
    }

    window.__ensureHelpIframeForwarder = function(selector){
        const iframe = document.querySelector(selector);
        if(!iframe) return;
        iframe.addEventListener('load', () => install(iframe));
        // If already loaded initial page
        if(iframe.contentDocument && iframe.contentDocument.readyState === 'complete')
            install(iframe);
    };
})();