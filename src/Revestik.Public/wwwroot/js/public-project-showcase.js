/* FINAL-UX-04B: shared preview fallback and manual Home project navigation. No requests or timers. */
(() => {
  'use strict';

  // Keep the existing viewer group. A failed preview can use the viewer's
  // existing honest placeholder instead of retrying an already failed URL.
  for (const card of document.querySelectorAll('.home-project-showcase > .featured-project, .projects-index .project-portfolio-grid > .featured-project')) {
    const image = card.querySelector('.revestik-project-preview-photo');
    const fallback = card.querySelector('.home-project-image-fallback, .project-portfolio-image-fallback');
    const viewer = card.querySelector('[data-public-image]');
    if (!image || !fallback) continue;
    const failed = () => {
      image.hidden = true;
      fallback.hidden = false;
      if (viewer) {
        viewer.dataset.fullSrc = '';
        viewer.dataset.placeholderNote = fallback.textContent.trim();
      }
    };
    image.addEventListener('error', failed, { once: true });
    if (image.complete && image.naturalWidth === 0) failed();
  }

  // Only Home owns showcase navigation. The portfolio is always a static grid.
  const grid = document.querySelector('.home-project-showcase');
  if (!grid) return;
  const cards = [...grid.querySelectorAll(':scope > .featured-project')];
  const controls = grid.nextElementSibling;
  const desktop = window.matchMedia('(min-width: 64rem)');
  if (cards.length < 2 || !controls?.matches('[data-project-showcase-controls]')) return;
  const previous = controls.querySelector('[data-project-showcase-prev]');
  const next = controls.querySelector('[data-project-showcase-next]');
  const status = controls.querySelector('[data-project-showcase-status]');
  if (!previous || !next || !status) return;
  let active = 0;

  const render = () => {
    const compact = desktop.matches;
    cards.forEach((card, index) => { card.hidden = compact && index !== active; });
    controls.hidden = !compact;
    status.textContent = `${String(active + 1).padStart(2, '0')} / ${String(cards.length).padStart(2, '0')}`;
  };
  const move = delta => {
    if (!desktop.matches) return;
    active = (active + delta + cards.length) % cards.length;
    render();
  };
  // If the viewer opens from a mobile card, preserve that card when resizing
  // to desktop while the modal owns focus (the viewer restores opener focus).
  grid.addEventListener('click', event => {
    if (!event.target.closest?.('[data-public-image]')) return;
    const index = cards.findIndex(card => card.contains(event.target));
    if (index >= 0) active = index;
  });
  previous.addEventListener('click', () => move(-1));
  next.addEventListener('click', () => move(1));
  desktop.addEventListener('change', () => {
    const focused = document.activeElement;
    if (desktop.matches) {
      // If a mobile card has focus, keep it visible on switching to desktop.
      const focusedIndex = cards.findIndex(card => card.contains(focused));
      if (focusedIndex >= 0) active = focusedIndex;
    }
    const restoreFocus = !desktop.matches && controls.contains(focused);
    render();
    if (restoreFocus) cards[active].querySelector('.featured-project-link')?.focus({ preventScroll: true });
  });
  render();
})();
