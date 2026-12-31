window.sidebarExpandedWidth = 280;

window.setSidebarWidth = (width) => {
    const sidebar = document.querySelector('.app-sidebar');
    if (!sidebar) return;

    sidebar.style.width = width + 'px';
    const shell = sidebar.closest('.app-shell');
    if (shell) {
        shell.style.gridTemplateColumns = width + 'px minmax(0, 1fr)';
    }
};

window.toggleSidebarCollapse = (collapsed) => {
    const width = collapsed ? 60 : window.sidebarExpandedWidth;
    window.setSidebarWidth(width);
};

window.initSidebarResize = (handleElement, sidebarElement) => {
    if (!handleElement || !sidebarElement) return;

    const MIN_WIDTH = 220;
    const MAX_WIDTH = 600;

    let isDragging = false;
    let startX = 0;
    let startWidth = 0;

    const onMouseDown = (e) => {
        e.preventDefault();
        isDragging = true;
        startX = e.clientX;
        startWidth = sidebarElement.getBoundingClientRect().width;
        document.body.style.userSelect = 'none';
        document.body.style.cursor = 'ew-resize';

        document.addEventListener('mousemove', onMouseMove);
        document.addEventListener('mouseup', onMouseUp);
    };

    const onMouseMove = (e) => {
        if (!isDragging) return;
        let newWidth = startWidth + (e.clientX - startX);
        newWidth = Math.max(MIN_WIDTH, Math.min(MAX_WIDTH, newWidth));

        window.sidebarExpandedWidth = newWidth;
        window.setSidebarWidth(newWidth);
    };

    const onMouseUp = () => {
        if (!isDragging) return;
        isDragging = false;
        document.body.style.userSelect = '';
        document.body.style.cursor = '';
        document.removeEventListener('mousemove', onMouseMove);
        document.removeEventListener('mouseup', onMouseUp);
    };

    handleElement.addEventListener('mousedown', onMouseDown);
};

window.scrollToBottom = (element) => {
    if (element && element.scrollToBottom) {
        element.scrollToBottom();
    } else if (element) {
        element.scrollTop = element.scrollHeight;
    }
};

// Sticky auto-scroll: keeps the log pinned to the bottom while new lines arrive,
// but releases when the user scrolls up manually (and re-engages near the bottom).
window.initLogAutoScroll = (element) => {
    if (!element || element._autoScrollInit) return;
    element._autoScrollInit = true;

    let sticky = true;
    const STICKY_THRESHOLD = 24; // px from bottom that counts as "at bottom"

    element.addEventListener('scroll', () => {
        const distanceToBottom = element.scrollHeight - element.scrollTop - element.clientHeight;
        sticky = distanceToBottom <= STICKY_THRESHOLD;
    });

    new MutationObserver(() => {
        if (sticky) {
            element.scrollTop = element.scrollHeight;
        }
    }).observe(element, { childList: true, subtree: true, characterData: true });
};

window.downloadTextFile = (fileName, content) => {
    const blob = new Blob([content], { type: "text/plain;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
};

// Subtle toast notification (bottom-right, auto-dismiss).
window.showToast = (message) => {
    let container = document.querySelector('.app-toast-container');
    if (!container) {
        container = document.createElement('div');
        container.className = 'app-toast-container';
        document.body.appendChild(container);
    }

    const toast = document.createElement('div');
    toast.className = 'app-toast';
    toast.textContent = message;
    container.appendChild(toast);

    // Trigger enter transition on next frame.
    requestAnimationFrame(() => toast.classList.add('app-toast-visible'));

    setTimeout(() => {
        toast.classList.remove('app-toast-visible');
        toast.addEventListener('transitionend', () => toast.remove(), { once: true });
        // Fallback removal if transitionend doesn't fire.
        setTimeout(() => toast.remove(), 500);
    }, 2500);
};

// Esc-key handler for popup dialogs (registered/unregistered from Blazor).
window._escHandlerRef = null;

window.registerEscClose = (dotNetRef) => {
    window.unregisterEscClose();
    window._escHandlerRef = dotNetRef;
    document.addEventListener('keydown', window._escKeyDown);
};

window.unregisterEscClose = () => {
    if (window._escHandlerRef) {
        document.removeEventListener('keydown', window._escKeyDown);
        window._escHandlerRef = null;
    }
};

window._escKeyDown = (e) => {
    if (e.key === 'Escape' && window._escHandlerRef) {
        e.preventDefault();
        window._escHandlerRef.invokeMethodAsync('OnEscPressed');
    }
};

// Interactive waveform viewer: mouse wheel zoom (samplesPerPixel), slider pan.
window._wfState = null;

window.initWaveformViewer = (dotNetRef) => {
    window.disposeWaveformViewer();
    if (!dotNetRef) return;

    const viewer = document.querySelector('.wf-viewer');
    const slider = document.querySelector('.wf-slider');
    if (!viewer) return;

    const state = {
        viewer: viewer,
        slider: slider,
        dotNet: dotNetRef,
        wheelTimer: null,
        scrollTimer: null,
        dir: 0,
        anchor: 0.5,
        fraction: 0
    };

    state.onWheel = (e) => {
        e.preventDefault();
        const rect = state.viewer.getBoundingClientRect();
        state.anchor = rect.width > 0 ? Math.min(1, Math.max(0, (e.clientX - rect.left) / rect.width)) : 0.5;
        state.dir = e.deltaY < 0 ? -1 : 1; // -1 = zoom in, +1 = zoom out
        clearTimeout(state.wheelTimer);
        state.wheelTimer = setTimeout(() => {
            if (state.dotNet) state.dotNet.invokeMethodAsync('OnWaveformZoom', state.dir, state.anchor);
        }, 150);
    };

    state.onSlider = () => {
        if (!state.slider) return;
        const max = parseFloat(state.slider.max) || 1000;
        state.fraction = parseFloat(state.slider.value) / max;
        clearTimeout(state.scrollTimer);
        state.scrollTimer = setTimeout(() => {
            if (state.dotNet) state.dotNet.invokeMethodAsync('OnWaveformScroll', state.fraction);
        }, 120);
    };

    viewer.addEventListener('wheel', state.onWheel, { passive: false });
    if (slider) slider.addEventListener('input', state.onSlider);
    window._wfState = state;
};

window.disposeWaveformViewer = () => {
    const state = window._wfState;
    if (!state) return;
    clearTimeout(state.wheelTimer);
    clearTimeout(state.scrollTimer);
    state.viewer.removeEventListener('wheel', state.onWheel);
    if (state.slider) state.slider.removeEventListener('input', state.onSlider);
    window._wfState = null;
};

window.updateWaveformSlider = (value, enabled) => {
    const slider = document.querySelector('.wf-slider');
    if (!slider) return;
    slider.value = value;
    slider.disabled = !enabled;
};