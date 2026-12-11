export function waitForQuietElement(element, quietMs, timeoutMs) {
    return new Promise(resolve => {
        if (!element) {
            resolve();
            return;
        }
        let quietTimer = 0;
        let timeoutTimer = 0;
        const observer = new MutationObserver(() => {
            window.clearTimeout(quietTimer);
            quietTimer = window.setTimeout(done, quietMs);
        });
        function done() {
            observer.disconnect();
            window.clearTimeout(quietTimer);
            window.clearTimeout(timeoutTimer);
            resolve();
        }
        observer.observe(element, { childList: true, subtree: true, characterData: true });
        quietTimer = window.setTimeout(done, quietMs);
        timeoutTimer = window.setTimeout(done, timeoutMs);
    });
}
const scrollViewerSelector = ".dxbl-scroll-viewer-content";
export function copyScrollPosition(from, to) {
    const source = from?.querySelector(scrollViewerSelector);
    const target = to?.querySelector(scrollViewerSelector);
    if (source && target) {
        target.scrollTop = source.scrollTop;
        target.scrollLeft = source.scrollLeft;
    }
}
export function handOverFocus(from, to) {
    if (!from || !to || !from.contains(document.activeElement)) {
        return;
    }
    to.inert = false;
    const target = (to.querySelector(".dxbl-grid-focused-row [tabindex='0']") ?? to.querySelector(".dxbl-grid-focused-row [tabindex]"));
    target?.focus({ preventScroll: true });
}
export function getGridColumnCount(element, selector) {
    const grid = element?.querySelector(selector);
    if (!grid) {
        return 0;
    }
    return getComputedStyle(grid).gridTemplateColumns.split(" ").filter(track => track.length > 0).length;
}
const gridColumnObservers = new WeakMap();
export function observeGridColumns(element, selector, dotNetHelper) {
    if (!element) {
        return;
    }
    unobserveGridColumns(element);
    let columns = getGridColumnCount(element, selector);
    const observer = new ResizeObserver(() => {
        const current = getGridColumnCount(element, selector);
        if (current > 0 && current !== columns) {
            columns = current;
            dotNetHelper.invokeMethodAsync("ColumnsChanged", current).catch(() => { });
        }
    });
    observer.observe(element);
    gridColumnObservers.set(element, observer);
}
export function unobserveGridColumns(element) {
    const observer = element ? gridColumnObservers.get(element) : undefined;
    if (observer) {
        observer.disconnect();
        gridColumnObservers.delete(element);
    }
}
const galleryHovers = new WeakMap();
const galleryHoverAttribute = "data-xaf-me-gallery-hover";
const galleryHoverFirstDelay = 300;
const galleryHoverNextDelay = 80;
const galleryHoverLeaveDelay = 150;
export function observeGalleryHover(element, selector, dotNetHelper) {
    if (!element) {
        return;
    }
    unobserveGalleryHover(element);
    let pending = null;
    let shown = null;
    let showTimer = 0;
    let leaveTimer = 0;
    let token = 0;
    function show(tile) {
        window.clearTimeout(leaveTimer);
        if (tile === shown || tile === pending) {
            return;
        }
        window.clearTimeout(showTimer);
        pending = tile;
        showTimer = window.setTimeout(() => {
            pending = null;
            if (!tile.isConnected || !tile.matches(":hover, :focus-visible")) {
                return;
            }
            shown?.removeAttribute(galleryHoverAttribute);
            shown = tile;
            token++;
            tile.setAttribute(galleryHoverAttribute, token);
            dotNetHelper.invokeMethodAsync("HoverChanged", tile.dataset.image, token).catch(() => { });
        }, shown ? galleryHoverNextDelay : galleryHoverFirstDelay);
    }
    function hide() {
        window.clearTimeout(showTimer);
        window.clearTimeout(leaveTimer);
        pending = null;
        if (shown) {
            shown.removeAttribute(galleryHoverAttribute);
            shown = null;
            dotNetHelper.invokeMethodAsync("HoverChanged", null, 0).catch(() => { });
        }
    }
    function leave() {
        window.clearTimeout(showTimer);
        window.clearTimeout(leaveTimer);
        pending = null;
        leaveTimer = window.setTimeout(hide, galleryHoverLeaveDelay);
    }
    function onMouseOver(event) {
        const tile = event.target.closest(selector);
        if (tile) {
            show(tile);
        }
        else {
            leave();
        }
    }
    function onFocusIn(event) {
        const tile = event.target.closest(selector);
        if (tile && tile.matches(":focus-visible")) {
            show(tile);
        }
    }
    function onScroll() {
        if (shown) {
            hide();
        }
    }
    function onFocusOut() {
        if (!element.matches(":hover")) {
            leave();
        }
    }
    element.addEventListener("mouseover", onMouseOver);
    element.addEventListener("mouseleave", leave);
    element.addEventListener("focusin", onFocusIn);
    element.addEventListener("focusout", onFocusOut);
    element.addEventListener("scroll", onScroll, { capture: true, passive: true });
    galleryHovers.set(element, {
        hide,
        stop() {
            window.clearTimeout(showTimer);
            window.clearTimeout(leaveTimer);
            element.removeEventListener("mouseover", onMouseOver);
            element.removeEventListener("mouseleave", leave);
            element.removeEventListener("focusin", onFocusIn);
            element.removeEventListener("focusout", onFocusOut);
            element.removeEventListener("scroll", onScroll, { capture: true });
        }
    });
}
export function hideGalleryHover(element) {
    (element ? galleryHovers.get(element) : undefined)?.hide();
}
export function unobserveGalleryHover(element) {
    const hover = element ? galleryHovers.get(element) : undefined;
    if (hover) {
        hover.stop();
        galleryHovers.delete(element);
    }
}
const virtualListScrolls = new WeakMap();
const virtualListQuietMs = 200;
export async function scrollVirtualListTo(element, itemIndex, itemCount, selector, imageName, timeoutMs) {
    const scroller = element?.querySelector(scrollViewerSelector);
    if (!scroller || itemCount <= 0) {
        return;
    }
    const scroll = {};
    virtualListScrolls.set(element, scroll);
    let interrupted = false;
    let changed = performance.now();
    const interrupt = () => { interrupted = true; };
    const events = ["pointerdown", "keydown", "wheel"];
    const observer = new MutationObserver(() => { changed = performance.now(); });
    events.forEach(name => document.addEventListener(name, interrupt, { capture: true, passive: true }));
    observer.observe(element, { childList: true, subtree: true, attributes: true });
    function place() {
        scroller.scrollTop = Math.max(0, scroller.scrollHeight * itemIndex / itemCount - scroller.clientHeight / 2);
        return scroller.scrollTop;
    }
    try {
        const started = performance.now();
        let placed = place();
        let moved = started;
        while (!interrupted && virtualListScrolls.get(element) === scroll && performance.now() - started < timeoutMs) {
            const now = performance.now();
            const target = Array.from(element.querySelectorAll(selector)).find(candidate => candidate.dataset.image === imageName);
            if (!target) {
                if (Math.abs(scroller.scrollTop - placed) > 1) {
                    placed = place();
                    moved = now;
                }
            }
            else if (!isInScroller(target, scroller)) {
                target.scrollIntoView({ block: "center" });
                placed = scroller.scrollTop;
                moved = now;
            }
            else if (now - Math.max(changed, moved) >= virtualListQuietMs) {
                return;
            }
            await new Promise(resolve => requestAnimationFrame(resolve));
        }
    }
    finally {
        observer.disconnect();
        events.forEach(name => document.removeEventListener(name, interrupt, { capture: true }));
        if (virtualListScrolls.get(element) === scroll) {
            virtualListScrolls.delete(element);
        }
    }
}
function isInScroller(target, scroller) {
    const targetRect = target.getBoundingClientRect();
    const scrollerRect = scroller.getBoundingClientRect();
    return targetRect.top >= scrollerRect.top - 1 && targetRect.bottom <= scrollerRect.bottom + 1;
}
export function scrollIntoViewById(id) {
    document.getElementById(id)?.scrollIntoView({ block: "nearest" });
}
function getStorageKey(name) {
    return "xafModelEditor" + name + "|" + document.baseURI;
}
function readStored(name) {
    try {
        return localStorage.getItem(getStorageKey(name));
    }
    catch {
        return null;
    }
}
function writeStored(name, value) {
    try {
        if (value === null) {
            localStorage.removeItem(getStorageKey(name));
        }
        else {
            localStorage.setItem(getStorageKey(name), value);
        }
    }
    catch {
    }
}
export function keepModelEditorNode(path) {
    writeStored("Node", path);
}
export async function copyModelEditorText(element) {
    const textBox = element?.querySelector("textarea");
    if (!textBox) {
        return false;
    }
    if (navigator.clipboard) {
        try {
            await navigator.clipboard.writeText(textBox.value);
            return true;
        }
        catch {
        }
    }
    const focused = document.activeElement;
    textBox.focus();
    textBox.select();
    const copied = document.execCommand("copy");
    textBox.setSelectionRange(0, 0);
    focused?.focus();
    return copied;
}
export function loadModelEditorNode() {
    const path = readStored("Node");
    return path && path.length <= 1024 ? path : null;
}
export function initModelEditorSplitter(handle) {
    const tree = handle?.previousElementSibling;
    const container = handle?.parentElement;
    if (!tree || !container || handle.dataset.xafSplitter) {
        return;
    }
    handle.dataset.xafSplitter = "true";
    const getLimits = () => {
        const remSize = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
        const min = parseFloat(getComputedStyle(tree).minWidth) || 15 * remSize;
        return { min: min, max: Math.max(min, container.clientWidth - 20 * remSize) };
    };
    const setWidth = (width) => {
        const limits = getLimits();
        tree.style.width = Math.round(Math.min(Math.max(width, limits.min), limits.max)) + "px";
    };
    const showValue = () => {
        const limits = getLimits();
        handle.setAttribute("aria-valuemin", String(Math.round(limits.min)));
        handle.setAttribute("aria-valuemax", String(Math.round(limits.max)));
        handle.setAttribute("aria-valuenow", String(Math.round(tree.getBoundingClientRect().width)));
    };
    const keep = () => {
        writeStored("TreeWidth", tree.style.width ? String(Math.round(tree.getBoundingClientRect().width)) : null);
    };
    const kept = parseFloat(readStored("TreeWidth") ?? "");
    if (kept > 0) {
        setWidth(kept);
    }
    showValue();
    let startX = 0;
    let startWidth = 0;
    let dragging = false;
    handle.addEventListener("pointerdown", ev => {
        if (ev.button !== 0) {
            return;
        }
        dragging = true;
        startX = ev.clientX;
        startWidth = tree.getBoundingClientRect().width;
        handle.setPointerCapture(ev.pointerId);
        handle.classList.add("xaf-me-splitter-dragging");
        ev.preventDefault();
        handle.focus({ preventScroll: true });
    });
    handle.addEventListener("pointermove", ev => {
        if (dragging) {
            setWidth(startWidth + ev.clientX - startX);
        }
    });
    const endDrag = () => {
        if (dragging) {
            dragging = false;
            handle.classList.remove("xaf-me-splitter-dragging");
            keep();
            showValue();
        }
    };
    handle.addEventListener("pointerup", endDrag);
    handle.addEventListener("pointercancel", endDrag);
    handle.addEventListener("dblclick", () => {
        tree.style.width = "";
        keep();
        showValue();
    });
    handle.addEventListener("keydown", ev => {
        if (ev.key === "ArrowLeft" || ev.key === "ArrowRight") {
            const step = ev.shiftKey ? 64 : 16;
            setWidth(tree.getBoundingClientRect().width + (ev.key === "ArrowLeft" ? -step : step));
            keep();
            showValue();
            ev.preventDefault();
        }
    });
}
function getModelEditorTreeCommand(ev, target) {
    if (!target.closest?.(".xaf-me-tree") || target.closest(".xaf-me-search")) {
        return null;
    }
    const ctrl = ev.ctrlKey || ev.metaKey;
    if (ctrl && !ev.altKey && !ev.shiftKey) {
        return ev.code === "KeyC" ? "Copy" : ev.code === "KeyV" ? "Paste" : null;
    }
    if (ev.altKey && !ctrl && !ev.shiftKey) {
        return ev.key === "ArrowUp" ? "MoveUp" : ev.key === "ArrowDown" ? "MoveDown" : null;
    }
    if (ctrl || ev.altKey || ev.shiftKey) {
        return null;
    }
    return ev.code === "Delete" ? "Delete" : ev.key === "ArrowRight" ? "Expand" : ev.key === "ArrowLeft" ? "Collapse" : null;
}
function getModelEditorTreeRow(target) {
    const index = Number(target.closest?.("[data-visible-index]")?.getAttribute("data-visible-index"));
    return Number.isInteger(index) ? index : -1;
}
function getModelEditorTreeGeneration(target) {
    const generation = Number(target.closest?.("[data-xaf-me-generation]")?.getAttribute("data-xaf-me-generation"));
    return Number.isInteger(generation) ? generation : 0;
}
const isMacOS = /Mac|iPhone|iPad/.test(navigator.userAgentData?.platform ?? navigator.platform);
function isModelEditorTextField(target) {
    return target.isContentEditable || target.tagName === "TEXTAREA"
        || (target.tagName === "INPUT" && !["checkbox", "radio", "button"].includes(target.type));
}
const modelEditorShortcuts = new Map();
export function registerModelEditorShortcuts(element, dotNetHelper) {
    if (!element) {
        return;
    }
    unregisterModelEditorShortcuts(element);
    const onKeyDown = (ev) => {
        if (!element.isConnected) {
            unregisterModelEditorShortcuts(element);
            return;
        }
        const target = ev.target;
        if (ev.altKey && !ev.ctrlKey && !ev.metaKey && !ev.shiftKey && (ev.key === "ArrowLeft" || ev.key === "ArrowRight")
            && !(isMacOS && isModelEditorTextField(target))) {
            ev.preventDefault();
            ev.stopPropagation();
            if (target === document.body || element.contains(target)) {
                if (isModelEditorTextField(target)) {
                    target.blur();
                }
                dotNetHelper.invokeMethodAsync(ev.key === "ArrowLeft" ? "GoBack" : "GoForward").catch(() => { });
            }
            return;
        }
        if (!(target === document.body || element.contains(target))) {
            return;
        }
        if (target.closest?.(".xaf-me-preview")) {
            return;
        }
        const treeCommand = getModelEditorTreeCommand(ev, target);
        if (treeCommand) {
            ev.preventDefault();
            ev.stopPropagation();
            dotNetHelper.invokeMethodAsync(treeCommand, getModelEditorTreeRow(target), getModelEditorTreeGeneration(target)).catch(() => { });
            return;
        }
        if (!(ev.ctrlKey || ev.metaKey) || ev.altKey || ev.shiftKey) {
            return;
        }
        if (ev.code === "KeyF") {
            const searchBox = element.querySelector(".xaf-me-search-box input");
            if (searchBox && searchBox.offsetParent) {
                ev.preventDefault();
                ev.stopPropagation();
                searchBox.focus();
                searchBox.select();
            }
            return;
        }
        if (ev.code !== "KeyS") {
            return;
        }
        ev.preventDefault();
        ev.stopPropagation();
        const active = document.activeElement;
        if (active && element.contains(active)) {
            active.blur();
        }
        dotNetHelper.invokeMethodAsync("Save").catch(() => { });
    };
    modelEditorShortcuts.set(element, onKeyDown);
    window.addEventListener("keydown", onKeyDown, true);
}
export function unregisterModelEditorShortcuts(element) {
    for (const [registered, onKeyDown] of Array.from(modelEditorShortcuts)) {
        if (element ? registered === element : !registered.isConnected) {
            window.removeEventListener("keydown", onKeyDown, true);
            modelEditorShortcuts.delete(registered);
        }
    }
}
