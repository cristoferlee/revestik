// Progressive enhancement for Acabados; the existing SSR GET form remains the fallback.
(() => {
    const form = document.querySelector('.finishes-page .catalog-search');
    const input = form?.querySelector('input[name="search"]');
    if (!form || !input) return;

    // Native disclosure stays usable without JS. On small screens start collapsed;
    // do not close a panel that currently contains keyboard focus on resize.
    const panel = document.querySelector('.finishes-page .finishes-filter-panel');
    if (panel) {
        const mobile = window.matchMedia('(max-width: 860px)');
        const syncPanel = () => {
            if (!mobile.matches || panel.contains(document.activeElement)) panel.open = true;
            else panel.open = false;
        };
        syncPanel();
        mobile.addEventListener('change', syncPanel);
    }

    const locale = location.pathname.split('/')[1];
    const root = locale === 'en' ? '/en/finishes' : locale === 'de' ? '/de/oberflaechen' : '/es/acabados';
    const suggestions = document.createElement('div');
    suggestions.className = 'finishes-suggestions';
    suggestions.id = 'finishes-search-suggestions';
    suggestions.setAttribute('role', 'listbox');
    suggestions.setAttribute('aria-label', locale === 'en' ? 'Product suggestions' :
        locale === 'de' ? 'Produktvorschläge' : 'Sugerencias de productos');
    suggestions.hidden = true;
    form.append(suggestions);
    input.setAttribute('role', 'combobox');
    input.setAttribute('aria-controls', suggestions.id);
    input.setAttribute('aria-autocomplete', 'list');
    input.setAttribute('aria-expanded', 'false');
    input.setAttribute('autocomplete', 'off');
    let controller = null;
    let timer = null;
    let selected = -1;
    let options = [];

    function clearSuggestions() {
        suggestions.hidden = true;
        suggestions.replaceChildren();
        selected = -1;
        options = [];
        input.setAttribute('aria-expanded', 'false');
        input.removeAttribute('aria-activedescendant');
    }
    function close() {
        clearTimeout(timer);
        timer = null;
        const previous = controller;
        controller = null;
        previous?.abort();
        clearSuggestions();
    }
    function focusOption(index) {
        selected = index;
        options.forEach((option, i) => {
            option.classList.toggle('is-selected', i === index);
            option.setAttribute('aria-selected', String(i === index));
        });
        if (index >= 0) {
            const option = options[index];
            input.setAttribute('aria-activedescendant', option.id);
            // Scroll only the suggestion popup, not the document or sticky header.
            const top = option.offsetTop;
            const bottom = top + option.offsetHeight;
            if (top < suggestions.scrollTop) suggestions.scrollTop = top;
            else if (bottom > suggestions.scrollTop + suggestions.clientHeight)
                suggestions.scrollTop = bottom - suggestions.clientHeight;
        } else input.removeAttribute('aria-activedescendant');
    }
    function show(items) {
        clearSuggestions();
        if (!Array.isArray(items) || !items.length || document.activeElement !== input || document.hidden) return;
        for (const item of items.slice(0, 6)) {
            if (typeof item?.slug !== 'string' || !/^[a-z0-9-]{1,160}$/.test(item.slug)) continue;
            const option = document.createElement('a');
            option.id = `finishes-suggestion-${options.length}`;
            option.setAttribute('role', 'option');
            option.setAttribute('aria-selected', 'false');
            option.tabIndex = -1;
            option.href = `${root}/${encodeURIComponent(item.slug)}`;
            option.className = 'finishes-suggestion';
            const translation = item.translations?.find(x => x.languageCode === locale) ||
                item.translations?.find(x => x.languageCode === 'es');
            option.textContent = translation?.name || item.slug;
            suggestions.append(option);
            options.push(option);
        }
        suggestions.hidden = options.length === 0;
        input.setAttribute('aria-expanded', String(!suggestions.hidden));
    }
    function scheduleSearch() {
        close();
        const text = input.value.trim();
        if (!text || text.length > 100 || document.activeElement !== input || document.hidden) return;
        const categoryId = form.querySelector('input[name="categoryId"]')?.value;
        const subcategoryId = form.querySelector('input[name="subcategoryId"]')?.value;
        timer = setTimeout(async () => {
            timer = null;
            const current = new AbortController();
            controller = current;
            try {
                const params = new URLSearchParams({ search: text, page: '1', pageSize: '6' });
                if (categoryId) params.set('categoryId', categoryId);
                if (subcategoryId) params.set('subcategoryId', subcategoryId);
                const response = await fetch(`/api/public/catalog/products?${params}`, {
                    method: 'GET', credentials: 'omit', cache: 'no-store', signal: current.signal
                });
                if (current !== controller) return;
                if (!response.ok) { clearSuggestions(); return; }
                const data = await response.json();
                if (current === controller && input.value.trim() === text) show(data.items || []);
            } catch (error) {
                if (current === controller && error?.name !== 'AbortError') clearSuggestions();
            } finally {
                if (current === controller) controller = null;
            }
        }, 300);
    }
    input.addEventListener('input', event => {
        if (event.isComposing) { close(); return; }
        scheduleSearch();
    });
    input.addEventListener('compositionend', scheduleSearch);
    input.addEventListener('keydown', event => {
        if (event.isComposing) return;
        if (event.key === 'Escape') {
            if (!suggestions.hidden || timer !== null || controller !== null) {
                event.preventDefault();
                event.stopPropagation();
                close();
            }
            return;
        }
        if (suggestions.hidden || !options.length) return;
        if (event.key === 'ArrowDown') { event.preventDefault(); focusOption((selected + 1) % options.length); }
        if (event.key === 'ArrowUp') { event.preventDefault(); focusOption(selected <= 0 ? options.length - 1 : selected - 1); }
        if (event.key === 'Enter' && selected >= 0) {
            event.preventDefault();
            const href = options[selected].href;
            close();
            window.location.assign(href);
        }
    });
    // Keep focus on the combobox while a pointer selects an option. Native links
    // still handle clicks and touch activation; no delayed blur timer is needed.
    suggestions.addEventListener('pointerdown', event => {
        if (event.button === 0 && event.target.closest('.finishes-suggestion')) event.preventDefault();
    });
    input.addEventListener('blur', close);
    form.addEventListener('submit', close);
    document.addEventListener('visibilitychange', () => { if (document.hidden) close(); });
    window.addEventListener('pagehide', close);
})();
