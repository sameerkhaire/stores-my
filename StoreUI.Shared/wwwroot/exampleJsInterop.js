// This is a JavaScript module that is loaded on demand. It can export any number of
// functions, and may import other JavaScript modules if required.

export function showPrompt(message) {
  return prompt(message, 'Type anything here');
}

export function setupKeyboardHandler(dotNetHelper) {
    const updateViewportOnFocus = () => {
        const activeElement = document.activeElement;
        if (activeElement && activeElement.tagName === "INPUT") {
            activeElement.scrollIntoView({ behavior: "smooth", block: "center" });
        }
    };

    window.addEventListener("focusin", updateViewportOnFocus); // Keyboard opened
    window.addEventListener("focusout", updateViewportOnFocus); // Keyboard closed
}