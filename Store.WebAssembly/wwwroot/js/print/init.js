'use strict'

const printTypes = ['pdf', 'html', 'image', 'json', 'raw-html', 'screen']

const Initializer = {
    init(args) {
        return new Promise(async (resolve, reject) => {
            try {
                const params = {
                    printable: null,
                    fallbackPrintable: null,
                    type: 'pdf',
                    header: null,
                    headerStyle: 'font-weight: 300;',
                    footer: null,
                    footerStyle: 'font-weight: 300;',
                    maxWidth: 800,
                    properties: null,
                    gridHeaderStyle: 'font-weight: bold; padding: 5px; border: 1px solid #dddddd;',
                    gridStyle: 'border: 1px solid lightgray; margin-bottom: -1px;',
                    showModal: false,
                    onError: (error) => reject(error),
                    onLoadingStart: null,
                    onLoadingEnd: null,
                    onPrintDialogClose: () => resolve("Print dialog closed"),
                    onIncompatibleBrowser: () => resolve("Incompatible browser"),
                    modalMessage: 'Retrieving Document...',
                    frameId: 'printJS',
                    frameRemoveDelay: null,
                    printableElement: null,
                    documentTitle: 'Document',
                    targetStyle: ['clear', 'display', 'width', 'min-width', 'height', 'min-height', 'max-height'],
                    targetStyles: ['border', 'box', 'break', 'text-decoration'],
                    ignoreElements: [],
                    repeatTableHeader: true,
                    css: null,
                    style: null,
                    scanStyles: true,
                    base64: false,

                    // Deprecated
                    onPdfOpen: null,
                    font: 'TimesNewRoman',
                    font_size: '12pt',
                    honorMarginPadding: true,
                    honorColor: false,
                    imageStyle: 'max-width: 100%;'
                }

                // Process parameters
                switch (typeof args) {
                    case 'string':
                        params.printable = encodeURI(args)
                        params.fallbackPrintable = params.printable
                        params.type = arguments[1] || params.type
                        break
                    case 'object':
                        params.printable = args.printable
                        params.fallbackPrintable =
                            typeof args.fallbackPrintable !== 'undefined'
                                ? args.fallbackPrintable
                                : params.printable
                        params.fallbackPrintable = params.base64
                            ? `data:application/pdf;base64,${params.fallbackPrintable}`
                            : params.fallbackPrintable
                        for (const k in params) {
                            if (k === 'printable' || k === 'fallbackPrintable') continue
                            params[k] = typeof args[k] !== 'undefined' ? args[k] : params[k]
                        }
                        break
                    default:
                        throw new Error('Unexpected argument type! Expected "string" or "object", got ' + typeof args)
                }

                // Validate printable
                if (!params.printable) throw new Error('Missing printable information.')

                // Validate type
                if (
                    !params.type ||
                    typeof params.type !== 'string' ||
                    printTypes.indexOf(params.type.toLowerCase()) === -1
                ) {
                    throw new Error('Invalid print type. Available types are: pdf, html, image and json.')
                }

                // Feedback modal
                if (params.showModal) Modal.show(params)

                if (params.onLoadingStart) params.onLoadingStart()

                // Clean old frame
                const usedFrame = document.getElementById(params.frameId)
                if (usedFrame) usedFrame.parentNode.removeChild(usedFrame)

                const printFrame = document.createElement('iframe')
                if (await Browser.isFirefox()) {
                    printFrame.setAttribute(
                        'style',
                        'width: 1px; height: 100px; position: fixed; left: 0; top: 0; opacity: 0; border-width: 0; margin: 0; padding: 0'
                    )
                } else {
                    printFrame.setAttribute(
                        'style',
                        'visibility: hidden; height: 0; width: 0; position: absolute; border: 0'
                    )
                }
                printFrame.setAttribute('id', params.frameId)

                if (params.type !== 'pdf') {
                    printFrame.srcdoc = `<html lang="en"><head><title>${params.documentTitle}</title>`
                    if (params.css) {
                        if (!Array.isArray(params.css)) params.css = [params.css]
                        params.css.forEach(file => {
                            printFrame.srcdoc += `<link rel="stylesheet" href="${file}">`
                        })
                    }
                    printFrame.srcdoc += '</head><body></body></html>'
                }

                // Call print type with Promise
                switch (params.type) {
                    case 'pdf':
                        if (await Browser.isIE()) {
                            try {
                                console.info("Print.js doesn't support PDF printing in Internet Explorer.")
                                const win = window.open(params.fallbackPrintable, '_blank')
                                win.focus()
                                params.onIncompatibleBrowser()
                                resolve("Opened fallback PDF")
                            } catch (error) {
                                reject(error)
                            } finally {
                                if (params.showModal) Modal.close()
                                if (params.onLoadingEnd) params.onLoadingEnd()
                            }
                        } else {
                            Pdf.print(params, printFrame)
                                .then(() => resolve("PDF printed"))
                                .catch(err => reject(err))
                        }
                        break
                    case 'image':
                        Image.print(params, printFrame)
                            .then(() => resolve("Image printed"))
                            .catch(err => reject(err))
                        break
                    case 'html':
                        Html.print(params, printFrame)
                            .then(() => resolve("HTML printed"))
                            .catch(err => reject(err))
                        break
                    case 'raw-html':
                        RawHtml.print(params, printFrame)
                            .then(() => resolve("Raw HTML printed"))
                            .catch(err => reject(err))
                        break
                    case 'json':
                        Json.print(params, printFrame)
                            .then(() => resolve("JSON printed"))
                            .catch(err => reject(err))
                        break
                    case 'screen':
                        Screen.print(params)
                            .then(() => resolve("Screen printed"))
                            .catch(err => reject(err))
                        break
                }
            } catch (err) {
                reject(err)
            }
        })
    }
}

const printJS = (args) => Initializer.init(args)

if (typeof window !== 'undefined') {
    window.printJS = printJS
}

export default printJS
