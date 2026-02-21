const Browser = {
    // Firefox 1.0+
    isFirefox: async () => {
        return typeof InstallTrigger !== 'undefined';
    },

    getFirefoxMajorVersion: async (userAgent) => {
        userAgent = userAgent || navigator.userAgent;
        const firefoxVersionRegex = /firefox\/(\S+)/;
        const match = userAgent.toLowerCase().match(firefoxVersionRegex);
        if (match) {
            return match[1].split('.').map(x => parseInt(x))[0];
        }
        return undefined;
    },

    // Internet Explorer 6-11
    isIE: async () => {
        return navigator.userAgent.indexOf('MSIE') !== -1 || !!document.documentMode;
    },

    // Edge 20+
    isEdge: async () => {
        return !(await Browser.isIE()) && !!window.StyleMedia;
    },

    // Chrome 1+
    isChrome: async (context = window) => {
        return !!context.chrome;
    },

    // At least Safari 3+: "[object HTMLElementConstructor]"
    isSafari: async () => {
        return Object.prototype.toString.call(window.HTMLElement).indexOf('Constructor') > 0 ||
            navigator.userAgent.toLowerCase().indexOf('safari') !== -1;
    },

    // IOS Chrome
    isIOSChrome: async () => {
        return navigator.userAgent.toLowerCase().indexOf('crios') !== -1;
    }
};

window.Browser = Browser;

export default Browser;
