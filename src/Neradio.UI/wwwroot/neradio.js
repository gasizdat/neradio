// The screens share one scroll area, .main, which goes back to the top while a shorter screen shows.
// So Browse's scroll position is kept here, and Browse puts it back when it shows again.
(() => {
    let browseTop = 0;

    // Scroll events don't bubble, so this listens while they're captured. A scroll that comes after
    // Browse is gone, such as the one that clamps it, isn't Browse's.
    document.addEventListener('scroll', event => {
        const area = event.target;
        if (area instanceof Element && area.matches('.main') && area.querySelector('.browse'))
            browseTop = area.scrollTop;
    }, true);

    window.neradio = {
        restoreBrowseScroll: () => {
            document.querySelector('.main').scrollTop = browseTop;
        },
    };
})();
