(() => {
  const header = document.querySelector('[data-home-header]');
  if (header) {
    const navigation = header.querySelector('[data-home-navigation]');
    const language = header.querySelector('[data-home-language]');
    const account = header.querySelector('[data-home-account]');
    const accountToggle = account?.querySelector('summary');
    const closeAccount = (restoreFocus = false) => {
      if (!account?.open) return;
      account.open = false;
      if (restoreFocus) accountToggle?.focus();
    };
    const menuToggle = navigation?.querySelector('summary');
    const languageToggle = language?.querySelector('summary');
    const shell = header.querySelector('.home-header-shell');
    if (!navigation || !language || !menuToggle || !languageToggle || !shell) return;

    const desktopQuery = window.matchMedia('(min-width: 85rem)');
    const isDesktop = () => header.classList.contains('is-desktop');
    const closeLanguage = (restoreFocus = false) => {
      if (!language.open) return;
      language.open = false;
      if (restoreFocus) languageToggle.focus();
    };
    const closeMenu = (restoreFocus = false) => {
      if (isDesktop() || !navigation.open) return;
      closeLanguage();
      navigation.open = false;
      if (restoreFocus) menuToggle.focus();
    };
    const syncLayout = () => {
      const wasDesktop = isDesktop();
      const focusInside = navigation.contains(document.activeElement);
      const focusOnMenu = document.activeElement === menuToggle;
      const wasOpen = navigation.open;
      const wasLanguageOpen = language.open;
      const wantsDesktop = desktopQuery.matches;
      header.classList.toggle('is-desktop', wantsDesktop);
      if (wantsDesktop) {
        navigation.open = true;
        // Account labels, font preferences and translations may need more space.
        // Measure only on layout changes, not during scrolling.
        const cart = header.querySelector('[data-public-cart-link]');
        if (cart && (shell.scrollWidth > shell.clientWidth + 1 ||
            cart.getBoundingClientRect().right > shell.getBoundingClientRect().right)) {
          header.classList.remove('is-desktop');
        }
      }
      if (isDesktop()) {
        if (focusOnMenu) navigation.querySelector('nav a')?.focus();
      } else {
        navigation.open = focusInside || (!wasDesktop && wasOpen);
      }
      if (wasDesktop !== isDesktop() && wasLanguageOpen && !navigation.open) closeLanguage();
    };
    const syncScroll = () => {
      const compact = window.scrollY > 32;
      if (compact !== header.classList.contains('is-compact')) {
        header.classList.toggle('is-compact', compact);
      }
    };
    syncLayout();
    syncScroll();
    window.addEventListener('scroll', syncScroll, { passive: true });
    window.addEventListener('resize', syncLayout, { passive: true });
    window.addEventListener('pageshow', () => { syncLayout(); syncScroll(); });
    document.fonts?.ready.then(syncLayout);

    navigation.addEventListener('toggle', () => {
      if (!navigation.open) closeLanguage();
      else if (!isDesktop()) closeAccount();
    });
    account?.addEventListener('toggle', () => {
      if (account.open) {
        closeLanguage();
        closeMenu();
      }
    });
    language.addEventListener('toggle', () => {
      if (language.open) closeAccount();
    });
    document.addEventListener('click', event => {
      if (!(event.target instanceof Element)) return;
      if (account && !account.contains(event.target)) closeAccount(account.contains(document.activeElement));
      if (!language.contains(event.target)) closeLanguage(language.contains(document.activeElement));
      if (!navigation.contains(event.target)) closeMenu(navigation.contains(document.activeElement));
    });
    document.addEventListener('keydown', event => {
      if (event.key !== 'Escape' || event.defaultPrevented || !header.contains(event.target)) return;
      if (account?.open && account.contains(event.target)) {
        event.preventDefault();
        closeAccount(true);
      } else if (language.open && language.contains(event.target)) {
        event.preventDefault();
        closeLanguage(true);
      } else if (!isDesktop() && navigation.open) {
        event.preventDefault();
        closeMenu(true);
      }
    });
    return;
  }

  // Existing non-Home navigation remains unchanged.
  const button = document.querySelector('[data-menu-toggle]');
  const nav = document.querySelector('#primary-nav');
  if (!button || !nav) return;
  const close = () => { button.setAttribute('aria-expanded', 'false'); nav.classList.remove('is-open'); };
  button.addEventListener('click', () => {
    const open = button.getAttribute('aria-expanded') !== 'true';
    button.setAttribute('aria-expanded', String(open));
    nav.classList.toggle('is-open', open);
  });
  nav.addEventListener('click', event => { if (event.target.closest('a')) close(); });
  document.addEventListener('keydown', event => { if (event.key === 'Escape') { close(); button.focus(); } });
  document.addEventListener('click', event => { if (!nav.contains(event.target) && !button.contains(event.target)) close(); });
})();
