// The screens share one scroll area, .main, so each screen sets its scroll position as it shows:
// Browse puts back the position kept here, and the others start at the top.
(() => {
    const ScrollKeys = new Set(['ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End', ' ']);
    // How close a scroll of the list and the user's input are for the scroll to count as theirs: either
    // may come first, as the listeners are passive and the browser may scroll before it tells them.
    const UserScrollMs = 300;

    let browseTop = 0;
    // The Browse that watches its head, while it shows.
    let watched = null;
    let userInputAt = -Infinity;
    let scrolledAt = -Infinity;

    // Scroll events don't bubble, so this listens while they're captured. A scroll that comes after
    // Browse is gone, such as the next screen's, isn't Browse's.
    document.addEventListener('scroll', event => {
        const area = event.target;
        if (area instanceof Element && area.matches('.main') && area.querySelector('.browse')) {
            browseTop = area.scrollTop;
            scrolledAt = performance.now();
            watched?.check();
            closeOnUserScroll();
        }
    }, true);

    // Input that scrolls the list: not in the search bar, where a swipe along the drop-down's chips or
    // Space on a chip doesn't, nor a key aimed at a field or a button. A press on .main itself is on its
    // scroll bar.
    const userInput = event => {
        const target = event.target;
        if (watched === null || !(target instanceof Element) || watched.bar.contains(target))
            return;
        if (event.type === 'keydown' && (!ScrollKeys.has(event.key) || target.closest('input, textarea, button')))
            return;
        if (event.type === 'pointerdown' && target !== watched.main)
            return;
        userInputAt = performance.now();
        closeOnUserScroll();
    };
    for (const type of ['wheel', 'touchmove', 'keydown', 'pointerdown'])
        document.addEventListener(type, userInput, { capture: true, passive: true });

    // Only while the drop-down is open, and once: the attribute is Browse's to draw, and is false
    // again once it has.
    const closeOnUserScroll = () => {
        const button = watched?.bar.querySelector('[aria-expanded="true"]');
        if (!button || Math.abs(scrolledAt - userInputAt) > UserScrollMs)
            return;
        button.setAttribute('aria-expanded', 'false');
        watched.browse.invokeMethodAsync('ListScrolled');
    };

    window.neradio = {
        restoreBrowseScroll: () => {
            document.querySelector('.main').scrollTop = browseTop;
        },
        scrollToTop: () => {
            document.querySelector('.main').scrollTop = 0;
        },
        // Tells Browse as the end of its head, its genre chips, scrolls up past the search bar's bottom
        // or back: checked at each scroll, and as the bar or the list's area changes size. Not an
        // IntersectionObserver, which misses a jump from below the area's bottom to above its top, as on
        // a window too short for the whole head.
        watchBrowse: browse => {
            watched?.stop();
            const main = document.querySelector('.main');
            const bar = main.querySelector('.search-bar');
            const chips = main.querySelector('.browse > .chips');
            let isAway = false;
            const check = () => {
                if (!chips.isConnected)
                    return stop();
                const away = chips.getBoundingClientRect().bottom <= bar.getBoundingClientRect().bottom;
                if (away === isAway)
                    return;
                isAway = away;
                browse.invokeMethodAsync('HeadScrolled', away);
            };
            const sizes = new ResizeObserver(() => {
                bar.style.setProperty('--room', `${main.clientHeight - bar.offsetHeight}px`);
                check();
            });
            const stop = () => {
                sizes.disconnect();
                watched = null;
            };
            sizes.observe(main);
            sizes.observe(bar);
            watched = { browse, main, bar, check, stop };
            check();
        },
        // The list from its first match, just under the bar; from Browse's top when the matches can't
        // scroll that far, as stopping short would leave the head half under the bar.
        showFirstMatch: () => {
            const { main, bar } = watched;
            const list = main.querySelector('.browse > :last-child');
            const top = main.scrollTop + list.getBoundingClientRect().top - main.getBoundingClientRect().top - bar.offsetHeight;
            main.scrollTop = top > main.scrollHeight - main.clientHeight ? 0 : top;
        },
    };
})();
