const delay = (ms) => new Promise(resolve => setTimeout(resolve, ms))

const Print = {
    // Returns a Promise so it can be awaited from C#
    // Example: await jsRuntime.InvokeAsync<boolean>("Print.send", params, frame);
    send: async (params, printFrame) => {
        return new Promise((resolve, reject) => {
            try {
                // Append iframe element to document body
                document.getElementsByTagName('body')[0].appendChild(printFrame)

                // Get iframe element
                const iframeElement = document.getElementById(params.frameId)

                // Wait for iframe to load all content
                iframeElement.onload = async () => {
                    try {
                        if (params.type === 'pdf') {
                            const isFirefox = await Browser.isFirefox()
                            const firefoxVersion = await Browser.getFirefoxMajorVersion()
                            if (isFirefox && firefoxVersion !== undefined && firefoxVersion < 110) {
                                await delay(1000) // Maintain legacy delay for older Firefox
                            }
                            await performPrint(iframeElement, params)
                            resolve(true)
                            return
                        }

                        // Get iframe element document
                        let printDocument = (iframeElement.contentWindow || iframeElement.contentDocument)
                        if (printDocument.document) printDocument = printDocument.document

                        // Append printable element to the iframe body
                        printDocument.body.appendChild(params.printableElement)

                        // Add custom style
                        if (params.type !== 'pdf' && params.style) {
                            const style = document.createElement('style')
                            style.innerHTML = params.style
                            printDocument.head.appendChild(style)
                        }

                        // If printing images, wait for them to load inside the iframe
                        const images = printDocument.getElementsByTagName('img')
                        if (images.length > 0) {
                            await loadIframeImages(Array.from(images))
                        }

                        await performPrint(iframeElement, params)
                        resolve(true)
                    } catch (innerError) {
                        params.onError && params.onError(innerError)
                        reject(innerError)
                    }
                }
            } catch (error) {
                params.onError && params.onError(error)
                reject(error)
            }
        })
    }
}

async function performPrint(iframeElement, params) {
    try {
        iframeElement.focus()

        const isEdge = await Browser.isEdge()
        const isIE = await Browser.isIE()

        if (isEdge || isIE) {
            try {
                iframeElement.contentWindow.document.execCommand('print', false, null)
            } catch (e) {
                await delay(1000)
                iframeElement.contentWindow.print()
            }
        } else {
            await delay(1000)
            iframeElement.contentWindow.print()
        }
    } catch (error) {
        params.onError && params.onError(error)
    } finally {
        const isFirefox = await Browser.isFirefox()
        const firefoxVersion = await Browser.getFirefoxMajorVersion()
        if (isFirefox && firefoxVersion !== undefined && firefoxVersion < 110) {
            // Move the iframe element off-screen and make it invisible
            iframeElement.style.visibility = 'hidden'
            iframeElement.style.left = '-1px'
        }
        // Assume cleanUp is globally available (unchanged from original context)
        if (typeof cleanUp === 'function') {
            cleanUp(params)
        }
    }
}

function loadIframeImages(images) {
    const promises = images.map(image => {
        if (image && image.src && image.src !== window.location.href) {
            return loadIframeImage(image)
        }
        return Promise.resolve()
    })
    return Promise.all(promises)
}

function loadIframeImage(image) {
    return new Promise(resolve => {
        const pollImage = () => {
            (!image ||
                typeof image.naturalWidth === 'undefined' ||
                image.naturalWidth === 0 ||
                !image.complete)
                ? setTimeout(pollImage, 500)
                : resolve()
        }
        pollImage()
    })
}

window.Print = Print
export default Print
