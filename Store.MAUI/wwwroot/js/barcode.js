window.getBarcodeBytes = (elementId, barcodeText) => {
    return new Promise((resolve, reject) => {
        try {
            let canvas = document.createElement("canvas");
            JsBarcode(canvas, barcodeText, {
                format: "UPC",
                lineColor: "#000",
                width: 2,
                height: 100,
                displayValue: true
            });

            let base64 = canvas.toDataURL("image/png"); // Convert canvas to Base64
            resolve(base64);
        } catch (error) {
            reject(error);
        }
    });
};