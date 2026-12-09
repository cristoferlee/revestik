// FINAL-UX-01F: independent Home galleries; no automatic rotation, retries or cart mutations.
(() => {
  'use strict';
  const language = document.documentElement.lang.toLowerCase().split('-')[0];
  const unavailable = ({ es: 'Fotografía no disponible', en: 'Photograph unavailable', de: 'Foto nicht verfügbar' })[language] || 'Fotografía no disponible';

  document.querySelectorAll('.featured-products [data-featured-gallery]').forEach(gallery => {
    const slides = [...gallery.querySelectorAll('[data-featured-slide]')];
    const image = gallery.querySelector('.featured-product-image');
    const previous = gallery.querySelector('[data-featured-prev]');
    const next = gallery.querySelector('[data-featured-next]');
    const status = gallery.querySelector('[data-featured-status]');
    if (!image || slides.length === 0) return;

    let active = 0;
    const failed = new Set();
    const fallback = document.createElement('span');
    fallback.className = 'featured-product-image-fallback';
    fallback.textContent = unavailable;
    fallback.setAttribute('role', 'status');
    fallback.hidden = true;
    image.append(fallback);

    const showActive = () => {
      slides.forEach((slide, index) => {
        const visible = index === active && !failed.has(slide);
        slide.hidden = !visible;
        slide.setAttribute('aria-hidden', String(!visible));
      });
      fallback.hidden = !failed.has(slides[active]);
    };
    const markFailed = slide => {
      failed.add(slide);
      showActive();
    };
    slides.forEach(slide => {
      slide.addEventListener('error', () => markFailed(slide));
      // A cached failure may occur before the deferred script runs.
      if (slide.getAttribute('src') && slide.complete && slide.naturalWidth === 0) markFailed(slide);
    });

    const render = () => {
      const slide = slides[active];
      if (slide.dataset.featuredSrc) {
        const source = slide.dataset.featuredSrc;
        delete slide.dataset.featuredSrc;
        slide.src = source;
      }
      showActive();
      if (status) status.textContent = `${active + 1} / ${slides.length}`;
    };
    if (slides.length > 1 && previous && next && status) {
      const move = step => {
        active = (active + step + slides.length) % slides.length;
        render();
      };
      previous.addEventListener('click', () => move(-1));
      next.addEventListener('click', () => move(1));
      gallery.classList.add('is-gallery-enhanced');
    }
    // The first photograph and both product links remain ordinary SSR content.
    render();
  });
})();

// FINAL-UX-02D: Acabados listing covers use the same no-retry failure policy.
// Missing covers already have a localized SSR fallback; no product detail fetch.
(() => {
  'use strict';
  document.querySelectorAll('.finishes-page .catalog-card-media').forEach(media => {
    const image = media.querySelector('img');
    const fallback = media.querySelector('.catalog-card-image-fallback');
    if (!image || !fallback) return;
    const markFailed = () => {
      image.hidden = true;
      fallback.hidden = false;
    };
    image.addEventListener('error', markFailed, { once: true });
    if (image.complete && image.naturalWidth === 0) markFailed();
  });
})();
