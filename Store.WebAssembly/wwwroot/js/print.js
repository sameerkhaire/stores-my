window.printPage = function () {
    window.print();
};

/**
 * Returns the HTML of the element with the given ID.
 * If no such element exists, returns an empty string.
 *
 * @param {string} divId - The ID of the <div> (or any element) to grab.
 * @returns {string} outerHTML of the element, or "" if not found.
 */
window.getHtmlFromDiv = function (divId) {
    const el = document.getElementById(divId);
    return el ? el.outerHTML : "";
};

/**
 * Prints HTML content directly by creating a hidden iframe.
 * This avoids opening a new browser tab.
 *
 * - Copies all stylesheets from the parent document to the iframe
 *   to ensure correct styling.
 * - Automatically removes the iframe after printing.
 *
 * @param {string} htmlContent - The HTML content to print.
 * @returns {Promise<void>} Resolves when printing is triggered and the iframe is scheduled for removal.
 */
window.printHtml = function (htmlContent) {

    return new Promise((resolve, reject) => {

        /**
         * Create a hidden iframe to host the printable content.
         */
        const iframe = document.createElement('iframe');
        iframe.style.position = 'absolute';
        iframe.style.width = '0';
        iframe.style.height = '0';
        iframe.style.border = '0';
        document.body.appendChild(iframe);

        /**
         * Write the provided HTML content into the iframe's document.
         */
        /*const printDocument = iframe.contentWindow.document;
        printDocument.open();
        printDocument.write(`<!DOCTYPE html><html lang="en"><head><title>Print</title></head><body>${htmlContent}</body></html>`);*/

        const printWindow = iframe.contentWindow || iframe;
        const printDocument = iframe.contentDocument || printWindow.document;

        // Build document structure manually
        const html = printDocument.createElement('html');
        const head = printDocument.createElement('head');
        const body = printDocument.createElement('body');

        const title = printDocument.createElement('title');
        title.textContent = 'Prints';
        head.appendChild(title);

        // Append content to body
        body.innerHTML = htmlContent;

        html.appendChild(head);
        html.appendChild(body);
        printDocument.documentElement.replaceWith(html);

        const promises = [];

        /**
         * Clone all stylesheets and style tags from the parent document
         * to the iframe to ensure correct styling.
         * Wait for external stylesheets to load.
         */
        /*        const styleSheets = document.querySelectorAll('link[rel="stylesheet"], style');
                styleSheets.forEach(node => {
                    const newNode = node.cloneNode(true);
                    printDocument.head.appendChild(newNode);
                    if (newNode.tagName === 'LINK' && newNode.rel === 'stylesheet') {
                        promises.push(new Promise(res => {
                            newNode.onload = res;
                            newNode.onerror = res;
                        }));
                    }
                });*/

        /**
         * Wait for all images in the printable content to finish loading.
         */
        const images = printDocument.querySelectorAll('img');
        images.forEach(img => {
            if (!img.complete) {
                promises.push(new Promise(res => {
                    img.onload = res;
                    img.onerror = res;
                }));
            }
        });

        printDocument.close();

        /**
         * Triggers the print dialog for the iframe and schedules its removal.
         */
        const proceedToPrint = () => {
            console.log("Proceeding to print the content...");
            try {
                iframe.contentWindow.focus();
                console.log(iframe.contentDocument.documentElement.outerHTML);
                iframe.contentWindow.print();
                resolve(); // Resolve the promise right after calling print().
            } catch (e) {
                console.error("Error triggering print:", e);
                reject(e); // Reject the promise on error.
            }

            /**
             * Removes the iframe from the DOM after printing is complete.
             * Also acts as a fallback with a timeout in case the afterprint event does not fire.
             */
            const afterPrint = () => {
                console.log("After printing...");
                if (iframe.parentNode) {
                    document.body.removeChild(iframe);
                }
                if (iframe.contentWindow) {
                    iframe.contentWindow.removeEventListener('afterprint', afterPrint);
                }
            };

            if (iframe.contentWindow) {
                iframe.contentWindow.addEventListener('afterprint', afterPrint);
            }
            setTimeout(afterPrint, 3000);
        };

        /**
         * Wait for all stylesheets and images to load before printing.
         * If any resource fails to load, proceed to print anyway.*/

        Promise.all(promises).then(() => {
            console.log("Promise all");
            // Delay to allow DOM rendering to finish
            requestAnimationFrame(() => {
                setTimeout(proceedToPrint, 100);
            });
        }).catch(err => {
            console.error("Error loading resources for printing:", err);
            setTimeout(proceedToPrint, 100);
        });
    });
}

window.printFullHtml = function (fullHtmlContent) {
    return new Promise((resolve, reject) => {
        const iframe = document.createElement('iframe');

        iframe.style.position = 'absolute';
        iframe.style.width = '0';
        iframe.style.height = '0';
        iframe.style.border = '0';
        iframe.style.visibility = 'hidden';

        // A rejection timeout in case something goes wrong
        const printTimeout = setTimeout(() => {
            if (iframe.parentNode) {
                document.body.removeChild(iframe);
            }
            reject(new Error("Printing timed out. The iframe may have failed to load resources."));
        }, 10000);

        iframe.onload = () => {
            const printWindow = iframe.contentWindow;
            const doc = iframe.contentDocument || printWindow.document;
            const promises = [];

            // 1. Create promises to wait for all stylesheets to load
            const links = doc.querySelectorAll('link[rel="stylesheet"]');
            links.forEach(link => {
                promises.push(new Promise((res) => {
                    link.addEventListener('load', res);
                    link.addEventListener('error', res); // Resolve even on error to not block printing
                }));
            });

            // 2. Create promises to wait for all images to load
            const images = doc.querySelectorAll('img');
            images.forEach(img => {
                if (!img.complete) {
                    promises.push(new Promise((res) => {
                        img.addEventListener('load', res);
                        img.addEventListener('error', res); // Resolve on error
                    }));
                }
            });

            // 3. Wait for all resources, then print
            Promise.all(promises).then(() => {
                // Use requestAnimationFrame to ensure the browser has painted the content
                requestAnimationFrame(() => {
                    // This final setTimeout ensures the print command is queued after any pending browser rendering tasks.
                    setTimeout(() => {
                        try {
                            const cleanup = () => {
                                clearTimeout(printTimeout);
                                printWindow.removeEventListener('afterprint', cleanup);
                                if (iframe.parentNode) {
                                    document.body.removeChild(iframe);
                                }
                                resolve();
                            };
                            printWindow.addEventListener('afterprint', cleanup);

                            printWindow.focus();
                            printWindow.print();

                        } catch (e) {
                            clearTimeout(printTimeout);
                            if (iframe.parentNode) {
                                document.body.removeChild(iframe);
                            }
                            reject(e);
                        }
                    }, 1500); // A zero delay is key here.
                });
            });
        };

        iframe.srcdoc = fullHtmlContent;
        document.body.appendChild(iframe);
    });
};

/**
 * Opens a new window with the specified URL and prints its content.
 *
 * - Alerts the user if popups are blocked.
 * - Automatically closes the print window after printing.
 *
 * @param {string} url - The URL of the page to print.
 */
function printCustomPage(url) {
    const printWindow = window.open(url, '_blank');

    if (!printWindow) {
        alert('Please allow popups for this website to print content.');
        return;
    }

    // Wait for the new window to finish loading before printing.
    printWindow.onload = function () {
        printWindow.focus();
        printWindow.print();

        // Close the window automatically after printing.
        printWindow.addEventListener('afterprint', () => printWindow.close());
    };
}