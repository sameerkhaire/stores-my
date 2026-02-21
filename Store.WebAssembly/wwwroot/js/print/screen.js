const Screen = {
    print: (params) => {
        return new Promise(async (resolve, reject) => {
            try {
                // If Edge or IE, try catch with execCommand
                if (await Browser.isEdge() || await Browser.isIE()) {
                    try {
                        window.document.execCommand('print', false, null);
                        resolve(); // Resolve immediately after command
                    } catch (e) {
                        setTimeout(() => {
                            window.print();
                            resolve();
                        }, 1000);
                    }
                } else {
                    // Other browsers
                    setTimeout(() => {
                        window.print();
                        resolve();
                    }, 1000);
                }
            } catch (error) {
                if (params?.onError) {
                    params.onError(error);
                }
                reject(error); // Reject the promise so Blazor sees the failure
            }
        });
    }
};

window.Screen = Screen;
export default Screen;
