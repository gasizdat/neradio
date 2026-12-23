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

    // Input that may scroll the list, the bar's included: only a scroll of .main itself pairs with it, not
    // the drop-down's own or its chips' sideways one. Not a key aimed at a field, nor Space on a button,
    // which presses it. A press on .main itself is on its scroll bar.
    const userInput = event => {
        const target = event.target;
        if (watched === null || !(target instanceof Element))
            return;
        const isKeyKept = target.closest('input, textarea') || event.key === ' ' && target.closest('button');
        if (event.type === 'keydown' && (!ScrollKeys.has(event.key) || isKeyKept))
            return;
        if (event.type === 'pointerdown' && target !== watched.main)
            return;
        userInputAt = performance.now();
        closeOnUserScroll();
    };
    for (const type of ['wheel', 'touchmove', 'keydown', 'pointerdown'])
        document.addEventListener(type, userInput, { capture: true, passive: true });

    // The phone's page goes on drawing frames for as long as it asks for them after the app is sent home,
    // though the document says it's hidden, so the CSS stops the play button's waves by this attribute.
    const markHidden = () => document.documentElement.toggleAttribute('data-hidden', document.hidden);
    document.addEventListener('visibilitychange', markHidden);
    markHidden();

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
        // or back: checked at each scroll, and as the bar, the list's area or Browse changes size, as
        // when the catalog notice goes or the chips wrap anew. Not an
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
            sizes.observe(main.querySelector('.browse'));
            watched = { browse, main, bar, check, stop };
            check();
        },
        // Whether the window is 1280 px wide or wider, where the shell shows the Now playing pane, and a
        // call to the shell each time that changes. Called once, as the shell is the layout of every screen.
        watchWide: shell => {
            const wide = matchMedia('(min-width: 1280px)');
            wide.addEventListener('change', () => shell.invokeMethodAsync('WideChanged', wide.matches));
            return wide.matches;
        },
        // The list from its first match, just under the bar; from Browse's top when the matches can't
        // scroll that far, as stopping short would leave the head half under the bar. The scroll is the
        // app's, so the tap that chose in the drop-down doesn't pair with it and close it.
        showFirstMatch: () => {
            const { main, bar } = watched;
            const list = main.querySelector('.browse > :last-child');
            const top = main.scrollTop + list.getBoundingClientRect().top - main.getBoundingClientRect().top - bar.offsetHeight;
            main.scrollTop = top > main.scrollHeight - main.clientHeight ? 0 : top;
            userInputAt = -Infinity;
        },
        // The SVG of a data: URL as a PNG in Base64, its longer side 512 px, the size of the media controls'
        // logos, or null when it can't be drawn. toDataURL, as a hidden page may get no time for toBlob.
        drawSvg: async url => {
            const image = new Image();
            image.src = url;
            try {
                // Not its load event, which never comes to a page that Android has frozen in the background.
                await image.decode();
            } catch {
                return null;
            }
            const longer = Math.max(image.naturalWidth, image.naturalHeight);
            if (longer === 0)
                return null;
            const canvas = document.createElement('canvas');
            canvas.width = Math.max(1, Math.round(image.naturalWidth * 512 / longer));
            canvas.height = Math.max(1, Math.round(image.naturalHeight * 512 / longer));
            canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
            return canvas.toDataURL('image/png').split(',')[1];
        },
    };
})();
