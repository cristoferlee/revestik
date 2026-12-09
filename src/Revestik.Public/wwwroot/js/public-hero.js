// HOME-01B.1: lightweight, accessible automatic carousel; no dependencies.
(() => {
  const prefersReducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  document.querySelectorAll('[data-hero-gallery]').forEach(gallery => {
    const isArchitecturalHero = gallery.matches('.home-hero[data-hero-gallery]');
    // Architectural Hero media fallback: retain the saved URL, never retry or fetch a substitute.
    if (isArchitecturalHero) {
      gallery.querySelectorAll('.hero-media-photo').forEach(photo => {
        const slide = photo.closest('[data-hero-slide]');
        if (!slide) return;
        const syncPhoto = () => slide.classList.toggle('is-image-unavailable', photo.complete && photo.naturalWidth === 0);
        photo.addEventListener('load', syncPhoto);
        photo.addEventListener('error', () => slide.classList.add('is-image-unavailable'));
        syncPhoto();
      });
    }
    const slides = [...gallery.querySelectorAll('[data-hero-slide]')];
    const indicators = [...gallery.querySelectorAll('[data-hero-indicator]')];
    const previous = gallery.querySelector('[data-hero-prev]');
    const next = gallery.querySelector('[data-hero-next]');
    const toggle = gallery.querySelector('[data-hero-pause]');
    const status = gallery.querySelector('[data-hero-status]');
    const pauseIcon = gallery.querySelector('[data-hero-pause-icon]');
    const heading = gallery.querySelector('[data-hero-heading]');
    const copy = gallery.querySelector('[data-hero-copy]');
    if (slides.length < 2 || !previous || !next || !toggle || !status) return;

    let active = 0;
    let userPaused = prefersReducedMotion.matches;
    let timer = null;
    const canRotate = () => !userPaused && !prefersReducedMotion.matches && !document.hidden && !gallery.matches(':hover') && !gallery.contains(document.activeElement);
    const render = () => {
      slides.forEach((slide, index) => {
        const selected = index === active;
        slide.classList.toggle('is-active', selected);
        slide.setAttribute('aria-hidden', String(!selected));
      });
      indicators.forEach((indicator, index) => indicator.classList.toggle('is-active', index === active));
      status.textContent = `${String(active + 1).padStart(2, '0')} / ${String(slides.length).padStart(2, '0')}`;
      if (heading) heading.textContent = slides[active].dataset.heroTitle || '';
      if (copy) copy.textContent = slides[active].dataset.heroDescription || '';
    };
    const updatePause = () => {
      const label = userPaused ? toggle.dataset.playLabel : toggle.dataset.pauseLabel;
      toggle.setAttribute('aria-label', label || 'Toggle slideshow');
      toggle.title = label || 'Toggle slideshow';
      toggle.setAttribute('aria-pressed', String(userPaused));
      if (pauseIcon) pauseIcon.textContent = userPaused ? '▶' : 'Ⅱ';
      // Reduced-motion users retain manual navigation; autoplay stays off.
      if (isArchitecturalHero) toggle.disabled = prefersReducedMotion.matches;
    };
    const stop = () => { if (timer !== null) { clearInterval(timer); timer = null; } };
    const sync = () => {
      stop();
      const rotating = canRotate();
      if (isArchitecturalHero) gallery.classList.toggle('is-rotating', rotating);
      if (rotating) timer = window.setInterval(() => {
        if (isArchitecturalHero) status.setAttribute('aria-live', 'off');
        active = (active + 1) % slides.length; render();
      }, 6000);
    };
    const move = delta => {
      if (isArchitecturalHero) status.setAttribute('aria-live', 'polite');
      active = (active + delta + slides.length) % slides.length; render(); sync();
    };
    previous.addEventListener('click', () => move(-1));
    next.addEventListener('click', () => move(1));
    toggle.addEventListener('click', () => { userPaused = !userPaused; updatePause(); sync(); });
    gallery.addEventListener('mouseenter', sync);
    gallery.addEventListener('mouseleave', sync);
    gallery.addEventListener('focusin', sync);
    gallery.addEventListener('focusout', () => requestAnimationFrame(sync));
    document.addEventListener('visibilitychange', sync);
    prefersReducedMotion.addEventListener('change', () => { if (prefersReducedMotion.matches) userPaused = true; updatePause(); sync(); });
    render(); updatePause(); sync();
    if (isArchitecturalHero) gallery.classList.add('is-hero-enhanced');
  });
})();

// FINAL-UX-06B: recover the decorative Solutions artwork if its saved photo fails.
// Capture load/error events to support replacement nodes without polling or retries.
(() => {
  const selector = '.editorial-page--solutions .editorial-hero--solutions .editorial-hero-photo';
  const sync = photo => {
    const art = photo.closest('.editorial-hero-art');
    if (art) art.classList.toggle('is-image-unavailable', photo.complete && photo.naturalWidth === 0);
  };
  const handle = event => {
    if (event.target instanceof HTMLImageElement && event.target.matches(selector)) sync(event.target);
  };
  document.addEventListener('load', handle, true);
  document.addEventListener('error', handle, true);
  document.querySelectorAll(selector).forEach(sync);
})();
