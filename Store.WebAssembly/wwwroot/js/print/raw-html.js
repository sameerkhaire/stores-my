const RawHtml = {
    print: (params, printFrame) => {
        return new Promise((resolve, reject) => {
            try {
                // Create printable element (container)
                params.printableElement = document.createElement('div');
                params.printableElement.setAttribute('style', 'width:100%');

                // Set our raw html as the printable element inner html content
                params.printableElement.innerHTML = params.printable;

                // Add header
                if (params.header) {
                    addHeader(params.printableElement, params);
                }

                // Add footer
                if (params.footer) {
                    addFooter(params.printableElement, params);
                }

                // Print html contents
                Print.send(params, printFrame);

                // Resolve immediately since nothing async actually happens
                resolve();
            } catch (err) {
                reject(err);
            }
        });
    }
};

window.RawHtml = RawHtml;
export default RawHtml;
