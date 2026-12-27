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

    // The Reorder screen's: the page to tell of a drag, its bar, and the drag under way.
    let order = null;
    let drag = null;
    // How near the list's top or bottom a drag scrolls it, in px, and the fastest it does, in px a second.
    const EdgeZone = 64;
    const EdgeSpeed = 900;
    // How far a pointer goes before the list scrolls for it, in px: a press near an edge alone moves nothing.
    const DragSlop = 8;

    // The gap between the drawn rows that's nearest the pointer, as the place of the row under it, and
    // where to draw the line that shows it.
    const findGap = (main, top, bottom, y) => {
        const rows = [...main.querySelectorAll('.reorder .row')];
        const next = rows.find(row => {
            const box = row.getBoundingClientRect();
            return y < box.top + box.height / 2;
        });
        const last = rows.at(-1);
        // The group can lose all its stations under a drag.
        if (!last)
            return { gap: 0, line: top };
        const edge = next ? next.getBoundingClientRect().top : last.getBoundingClientRect().bottom;
        const gap = next ? Number(next.dataset.place) : Number(last.dataset.place) + 1;
        return { gap, line: Math.min(Math.max(edge, top), bottom) };
    };

    // The list's part under the bar, where rows show and a drag can go.
    const listArea = () => ({
        top: order.bar.getBoundingClientRect().bottom,
        bottom: order.main.getBoundingClientRect().bottom,
    });

    // The room under the bar where it is now, for "Sort"'s choices.
    const fitSort = () => {
        const { top, bottom } = listArea();
        order.bar.style.setProperty('--room', `${bottom - top}px`);
    };

    const drawDrag = () => {
        const { top, bottom } = listArea();
        const y = Math.min(Math.max(drag.y, top + 1), bottom - 1);
        const { gap, line } = findGap(order.main, top, bottom, y);
        drag.gap = gap;
        drag.line.style.top = `${line}px`;
        drag.copy.style.top = `${drag.y - drag.grabbed}px`;
    };

    // Each frame, as the list scrolls under a pointer that's held still. By the time passed, not by the
    // frame, so it scrolls as fast on every screen.
    const stepDrag = time => {
        if (!drag.list.isConnected)
            return endDrag(false);
        const passed = Math.min(time - (drag.time ?? time), 100) / 1000;
        drag.time = time;
        const { top, bottom } = listArea();
        const above = Math.min(1, Math.max(0, top + EdgeZone - drag.y) / EdgeZone);
        const below = Math.min(1, Math.max(0, drag.y - (bottom - EdgeZone)) / EdgeZone);
        // Kept apart from scrollTop, which the browser rounds to whole device pixels.
        const speed = drag.isMoved ? (below - above) * EdgeSpeed : 0;
        drag.owed += speed * passed;
        const whole = Math.trunc(drag.owed);
        drag.owed -= whole;
        order.main.scrollTop += whole;
        drawDrag();
        drag.frame = requestAnimationFrame(stepDrag);
    };

    const endDrag = isDropped => {
        const ended = drag;
        if (isDropped && ended.list.isConnected)
            drawDrag();
        drag = null;
        cancelAnimationFrame(ended.frame);
        ended.copy.remove();
        ended.line.remove();
        for (const [type, listener] of Object.entries(dragListeners))
            ended.main.removeEventListener(type, listener);
        if (isDropped && ended.list.isConnected)
            order.page.invokeMethodAsync('Dragged', ended.gap);
    };

    // .main captures the pointer, not the handle: the dragged row leaves the page as the list scrolls,
    // and a capture of its own with it.
    const dragListeners = {
        pointermove: event => {
            if (event.pointerId !== drag.pointer)
                return;
            drag.y = event.clientY;
            drag.isMoved ||= Math.abs(drag.y - drag.startY) > DragSlop;
        },
        pointerup: event => {
            if (event.pointerId !== drag.pointer)
                return;
            drag.y = event.clientY;
            endDrag(true);
        },
        pointercancel: event => {
            if (event.pointerId === drag.pointer)
                endDrag(false);
        },
        // Not the handle's, which bubbles here as .main takes its capture over.
        lostpointercapture: event => {
            if (event.pointerId === drag.pointer && event.target === drag.main)
                endDrag(false);
        },
    };

    document.addEventListener('pointerdown', event => {
        const handle = event.target instanceof Element && event.target.closest('.drag-handle');
        // The bar isn't watched yet as the screen first shows.
        if (!handle || !order?.bar.isConnected || drag || event.button !== 0)
            return;
        event.preventDefault();
        const row = handle.closest('.row');
        const box = row.getBoundingClientRect();
        const copy = row.cloneNode(true);
        copy.classList.add('drag-copy');
        copy.style.left = `${box.left - 8}px`;
        copy.style.width = `${box.width + 16}px`;
        const line = document.createElement('div');
        line.className = 'drop-line';
        line.style.left = `${box.left}px`;
        line.style.width = `${box.width}px`;
        // Not in .main, whose children are Blazor's.
        document.body.append(copy, line);
        const { main } = order;
        main.setPointerCapture(event.pointerId);
        for (const [type, listener] of Object.entries(dragListeners))
            main.addEventListener(type, listener);
        const from = Number(row.dataset.place);
        const list = row.closest('.list');
        drag = { pointer: event.pointerId, main, list, copy, line, gap: from, y: event.clientY, startY: event.clientY, isMoved: false, grabbed: event.clientY - box.top, owed: 0 };
        // By its place as it's taken: the page knows the station from then on, as the list may change.
        order.page.invokeMethodAsync('Grabbed', from);
        drawDrag();
        drag.frame = requestAnimationFrame(stepDrag);
    });

    window.neradio = {
        // Once the Reorder screen's bar shows. Keeps the bar's height and the room under it in the CSS, and
        // takes the page to tell of a drag.
        watchOrder: page => {
            order?.sizes.disconnect();
            const main = document.querySelector('.main');
            const bar = main.querySelector('.order-bar');
            const sizes = new ResizeObserver(() => {
                main.style.setProperty('--bar', `${bar.offsetHeight}px`);
                fitSort();
            });
            sizes.observe(main);
            sizes.observe(bar);
            order = { page, main, bar, sizes };
        },
        // As "Sort" opens its choices too, as the bar is lower before the list has scrolled it to the top.
        fitSort,
        // Scrolls the list, if it must, so the row of that place shows under the bar. Virtualize may
        // have taken the row out of the page, so it goes to about its place first, by the height of a
        // row that's drawn.
        showPlace: place => {
            const { main, bar } = order;
            const show = tries => {
                const top = bar.getBoundingClientRect().bottom;
                const row = main.querySelector(`.reorder .row[data-place="${place}"]`);
                if (row) {
                    const box = row.getBoundingClientRect();
                    const bottom = main.getBoundingClientRect().bottom;
                    if (box.top < top)
                        main.scrollTop += box.top - top;
                    else if (box.bottom > bottom)
                        main.scrollTop += box.bottom - bottom;
                    return;
                }
                const drawn = main.querySelector('.reorder .row');
                if (!drawn || tries === 0)
                    return;
                const away = place - Number(drawn.dataset.place);
                main.scrollTop += drawn.getBoundingClientRect().top - top + away * drawn.offsetHeight;
                setTimeout(() => show(tries - 1), 50);
            };
            show(20);
        },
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
