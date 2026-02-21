window.printPage = () => {
    window.print();
};

/**
 * Returns the HTML of the element with the given ID.
 * If no such element exists, returns an empty string.
 *
 * @param {string} divId - The ID of the <div> (or any element) to grab.
 * @returns {string} outerHTML of the element, or "" if not found.
 */
window.getHtmlFromDiv = function(divId) {
    const el = document.getElementById(divId);
    return el ? el.outerHTML : "";
};