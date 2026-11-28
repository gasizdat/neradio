// The screens share one scroll area, .main, so each screen sets its scroll position as it shows:
// Browse puts back the position kept here, and the others start at the top.
(() => {
    let browseTop = 0;

    // Scroll events don't bubble, so this listens while they're captured. A scroll that comes after
    // Browse is gone, such as the next screen's, isn't Browse's.
    document.addEventListener('scroll', event => {
        const area = event.target;
        if (area instanceof Element && area.matches('.main') && area.querySelector('.browse'))
            browseTop = area.scrollTop;
    }, true);

    window.neradio = {
        restoreBrowseScroll: () => {
            document.querySelector('.main').scrollTop = browseTop;
        },
        scrollToTop: () => {
            document.querySelector('.main').scrollTop = 0;
        },
    };
})();
