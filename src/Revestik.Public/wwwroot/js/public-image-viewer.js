/* PUBLIC-GLASS-01A: progressive enhancement for explicitly selectable public photos.
   No framework dependency and no external media sources. */
(() => {
  'use strict';

  // FINAL-UX-03B / D2: move, rather than duplicate, the original photo nodes.
  // The active thumbnail uses a bounded canvas drawn from the already loaded image.
  const gallery = document.querySelector('.product-detail-page [data-product-gallery]');
  const photos = [...(gallery?.querySelectorAll('button[data-product-photo-index]') || [])];
  const refreshThumbnail = new WeakMap();
  function photoLabel(photo, open) {
    const label = open ? photo.dataset.photoOpenLabel : photo.dataset.photoSelectLabel;
    return photo.dataset.photoFailed === 'true' ? `${label} — ${photo.dataset.placeholderNote}` : label;
  }
  function markPhotoFailed(photo) {
    photo.dataset.photoFailed = 'true';
    photo.querySelector('img').hidden = true;
    photo.querySelector('[data-product-photo-fallback]').hidden = false;
    photo.setAttribute('aria-label', photoLabel(photo, photo.hasAttribute('aria-haspopup')));
    refreshThumbnail.get(photo)?.();
  }
  for (const photo of photos) {
    const image = photo.querySelector('img');
    image.addEventListener('error', () => markPhotoFailed(photo), { once: true });
    if (image.complete && image.naturalWidth === 0) markPhotoFailed(photo);
  }

  if (photos.length) {
    const main = gallery.querySelector('[data-product-stage]');
    const strip = gallery.querySelector('[data-product-photos]');
    const controls = gallery.querySelector('[data-product-controls]');
    const position = gallery.querySelector('[data-product-count]');
    if (main && strip) {
      const active = document.createElement('button');
      active.type = 'button';
      active.setAttribute('aria-pressed', 'true');
      const canvas = document.createElement('canvas');
      canvas.setAttribute('aria-hidden', 'true');
      const number = document.createElement('span');
      number.setAttribute('aria-hidden', 'true');
      active.append(canvas, number);
      let selected = -1;

      function drawThumbnail() {
        const photo = photos[selected];
        const image = photo.querySelector('img');
        const failed = photo.dataset.photoFailed === 'true';
        active.setAttribute('aria-label', photoLabel(photo, false));
        canvas.hidden = true;
        number.hidden = false;
        number.textContent = failed ? photo.dataset.placeholderNote : String(selected + 1);
        if (failed || !image.complete || !image.naturalWidth || !image.naturalHeight) return;
        const scale = Math.min(1, 160 / Math.max(image.naturalWidth, image.naturalHeight));
        canvas.width = Math.max(1, Math.round(image.naturalWidth * scale));
        canvas.height = Math.max(1, Math.round(image.naturalHeight * scale));
        try {
          const context = canvas.getContext('2d');
          if (!context) return;
          context.drawImage(image, 0, 0, canvas.width, canvas.height);
          // Do not upscale a low-resolution source even in its thumbnail.
          canvas.style.maxWidth = `min(100%, ${canvas.width}px)`;
          canvas.hidden = false;
          number.hidden = true;
        } catch { /* A numbered selection remains usable if canvas is unavailable. */ }
      }
      function asThumbnail(photo) {
        photo.removeAttribute('aria-haspopup');
        photo.setAttribute('aria-pressed', 'false');
        photo.setAttribute('aria-label', photoLabel(photo, false));
      }
      function select(index) {
        if (index === selected || index < 0 || index >= photos.length) return;
        if (selected >= 0) {
          const previous = photos[selected];
          refreshThumbnail.delete(previous);
          asThumbnail(previous);
          active.replaceWith(previous);
        }
        const photo = photos[index];
        selected = index;
        if (photos.length > 1) {
          photo.replaceWith(active);
          active.dataset.productPhotoIndex = String(index);
          active.setAttribute('aria-label', photoLabel(photo, false));
          refreshThumbnail.set(photo, drawThumbnail);
        }
        photo.removeAttribute('aria-pressed');
        photo.setAttribute('aria-haspopup', 'dialog');
        photo.setAttribute('aria-label', photoLabel(photo, true));
        main.append(photo);
        if (photos.length > 1) drawThumbnail();
        if (position) position.textContent = `${index + 1} / ${photos.length}`;
      }
      function moveSelection(step) {
        select((selected + step + photos.length) % photos.length);
      }
      for (const photo of photos) {
        asThumbnail(photo);
        photo.querySelector('img').addEventListener('load', () => refreshThumbnail.get(photo)?.());
      }
      select(0);
      gallery.classList.add('is-enhanced');
      main.hidden = false;
      strip.hidden = photos.length === 1;
      if (controls) controls.hidden = false;
      gallery.querySelector('[data-product-prev]')?.addEventListener('click', () => moveSelection(-1));
      gallery.querySelector('[data-product-next]')?.addEventListener('click', () => moveSelection(1));
      strip.addEventListener('click', event => {
        const button = event.target.closest?.('button[data-product-photo-index]');
        if (!button || !strip.contains(button)) return;
        event.stopPropagation(); // Thumbnails select; only the main photo opens the viewer.
        select(Number(button.dataset.productPhotoIndex));
        active.focus({ preventScroll: true });
      });
      gallery.addEventListener('keydown', event => {
        if (photos.length < 2 || !['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return;
        const button = event.target.closest?.('button[data-product-photo-index]');
        if (!button) return;
        const inStrip = strip.contains(button);
        event.preventDefault();
        if (event.key === 'Home') select(0);
        else if (event.key === 'End') select(photos.length - 1);
        else select((Number(button.dataset.productPhotoIndex) + (event.key === 'ArrowLeft' ? -1 : 1) + photos.length) % photos.length);
        (inStrip ? active : photos[selected]).focus({ preventScroll: true });
      });
    }
  }

  // FINAL-UX-05B: use the real rendered photo bounds to decide whether
  // hotspots can be displayed. Lists remain available on small/broken photos.
  const projectPhotos = [...document.querySelectorAll('.project-detail button[data-project-photo]')];
  function updateProjectHotspots(photo) {
    const image = photo.querySelector('img');
    const stage = photo.closest('.revestik-project-photo-stage');
    // K3.1: permit a bounded enlargement only for the selected cover.
    // Use decoded dimensions, not potentially stale persisted metadata.
    if (stage.classList.contains('is-cover')) {
      const loaded = photo.dataset.photoFailed !== 'true' && image.complete &&
        image.naturalWidth > 0 && image.naturalHeight > 0;
      if (loaded) {
        const widthLimit = `${Math.min(720, image.naturalWidth * 2)}px`;
        const ratio = String(image.naturalWidth / image.naturalHeight);
        if (stage.style.getPropertyValue('--project-cover-width-limit') !== widthLimit)
          stage.style.setProperty('--project-cover-width-limit', widthLimit);
        if (stage.style.getPropertyValue('--project-cover-ratio') !== ratio)
          stage.style.setProperty('--project-cover-ratio', ratio);
      }
      stage.classList.toggle('has-cover-dimensions', loaded);
    }
    const bounds = image.getBoundingClientRect();
    const stageBounds = stage.getBoundingClientRect();
    const sameSurface = Math.abs(bounds.width - stageBounds.width) < 1 &&
      Math.abs(bounds.height - stageBounds.height) < 1 &&
      Math.abs(bounds.x - stageBounds.x) < 1 && Math.abs(bounds.y - stageBounds.y) < 1;
    const figure = stage.closest('.project-photo-figure');
    const readable = photo.dataset.photoFailed !== 'true' && image.complete &&
      image.naturalWidth > 0 && sameSurface && bounds.width >= 360 && bounds.height >= 240;
    stage.classList.toggle('has-readable-hotspots', readable);
    // Retain the exact stored coordinates. If labels collide or leave the image,
    // use the accessible list instead of moving or clipping them.
    const labels = [...stage.querySelectorAll('.revestik-project-tag-pill')];
    const rects = labels.map(label => label.getBoundingClientRect());
    const visible = readable && rects.length > 0 && rects.every(r => r.width > 0 && r.height > 0);
    const overlaps = (a, b) => a.left < b.right && a.right > b.left && a.top < b.bottom && a.bottom > b.top;
    const zoom = photo.querySelector('.public-photo-zoom').getBoundingClientRect();
    const fits = visible && rects.every((r, i) =>
      r.left >= bounds.left && r.right <= bounds.right && r.top >= bounds.top && r.bottom <= bounds.bottom &&
      labels[i].scrollWidth <= labels[i].clientWidth + 1 && !overlaps(r, zoom) &&
      rects.slice(0, i).every(other => !overlaps(r, other)));
    stage.classList.toggle('has-readable-hotspots', fits);
    figure.classList.toggle('has-readable-hotspots', fits);
  }
  function markProjectPhotoFailed(photo) {
    photo.dataset.photoFailed = 'true';
    photo.querySelector('img').hidden = true;
    photo.querySelector('.project-photo-fallback').hidden = false;
    photo.setAttribute('aria-label', `${photo.dataset.imageLabel} — ${photo.dataset.placeholderNote}`);
    updateProjectHotspots(photo);
  }
  if (projectPhotos.length) {
    const updateAll = () => projectPhotos.forEach(updateProjectHotspots);
    const observer = typeof ResizeObserver === 'function' ? new ResizeObserver(entries => {
      for (const entry of entries) updateProjectHotspots(entry.target.closest('button[data-project-photo]'));
    }) : null;
    for (const photo of projectPhotos) {
      const image = photo.querySelector('img');
      image.addEventListener('load', () => updateProjectHotspots(photo));
      image.addEventListener('error', () => markProjectPhotoFailed(photo), { once: true });
      if (image.complete && image.naturalWidth === 0) markProjectPhotoFailed(photo);
      observer?.observe(image);
      updateProjectHotspots(photo);
    }
    window.addEventListener('resize', updateAll, { passive: true });
    document.fonts?.ready.then(updateAll);
  }

  const dialog = document.getElementById('public-image-viewer');
  if (!dialog || typeof dialog.showModal !== 'function') return;

  const stage = dialog.querySelector('[data-viewer-stage]');
  const title = dialog.querySelector('[data-viewer-title]');
  const count = dialog.querySelector('[data-viewer-count]');
  const previous = dialog.querySelector('[data-viewer-prev]');
  const next = dialog.querySelector('[data-viewer-next]');
  const close = dialog.querySelector('[data-viewer-close]');
  if (!stage || !title || !count || !previous || !next || !close) return;

  let images = [];
  let current = 0;
  let opener = null;

  function render() {
    const trigger = images[current];
    if (!trigger) return;
    const label = trigger.dataset.imageLabel || '';
    const productPhoto = trigger.hasAttribute('data-product-photo-index');
    const projectPhoto = trigger.hasAttribute('data-project-photo');
    const source = trigger.dataset.photoFailed === 'true' ? '' : (trigger.dataset.fullSrc || '');
    stage.replaceChildren();

    function showPlaceholder() {
      // Existing pages contain honest placeholders; never invent photography.
      const placeholder = document.createElement('div');
      placeholder.className = 'public-image-viewer-placeholder';
      const symbol = document.createElement('span');
      symbol.className = 'public-image-viewer-placeholder-mark';
      symbol.setAttribute('aria-hidden', 'true');
      symbol.textContent = '□';
      const note = document.createElement('span');
      note.className = 'public-image-viewer-placeholder-note';
      note.textContent = trigger.dataset.placeholderNote || label;
      placeholder.append(symbol, note);
      stage.replaceChildren(placeholder);
    }
    if (source) {
      const image = document.createElement('img');
      image.alt = label;
      image.decoding = 'async';
      if (productPhoto || projectPhoto) {
        image.addEventListener('error', () => {
          if (productPhoto) markPhotoFailed(trigger);
          else markProjectPhotoFailed(trigger);
          if (stage.contains(image)) showPlaceholder();
        }, { once: true });
      }
      stage.append(image);
      image.src = source;
    } else {
      showPlaceholder();
    }
    title.textContent = label;
    count.textContent = `${current + 1} / ${images.length}`;
    previous.disabled = images.length <= 1;
    next.disabled = images.length <= 1;
  }

  function move(step) {
    if (!dialog.open || images.length <= 1) return;
    current = (current + step + images.length) % images.length;
    render();
  }

  document.addEventListener('click', event => {
    const trigger = event.target.closest?.('[data-public-image]');
    if (!(trigger instanceof HTMLButtonElement) || dialog.open) return;
    const group = trigger.dataset.gallery || '';
    images = [...document.querySelectorAll('button[data-public-image]')]
      .filter(item => item.dataset.gallery === group);
    if (trigger.hasAttribute('data-product-photo-index')) {
      images = images.filter(item => item.hasAttribute('data-product-photo-index'))
        .sort((a, b) => Number(a.dataset.productPhotoIndex) - Number(b.dataset.productPhotoIndex));
      dialog.classList.add('product-photo-viewer');
    } else if (trigger.hasAttribute('data-project-photo')) {
      images = images.filter(item => item.hasAttribute('data-project-photo'));
      dialog.classList.add('project-photo-viewer');
    }
    current = images.indexOf(trigger);
    if (current < 0) return;
    opener = trigger;
    render();
    dialog.showModal();
    document.body.classList.add('public-viewer-open');
    close.focus();
  });

  close.addEventListener('click', () => dialog.close());
  previous.addEventListener('click', () => move(-1));
  next.addEventListener('click', () => move(1));
  dialog.addEventListener('click', event => {
    if (event.target === dialog) dialog.close();
  });
  dialog.addEventListener('keydown', event => {
    if (event.key === 'ArrowLeft') { event.preventDefault(); move(-1); }
    if (event.key === 'ArrowRight') { event.preventDefault(); move(1); }
  });
  dialog.addEventListener('close', () => {
    document.body.classList.remove('public-viewer-open');
    dialog.classList.remove('product-photo-viewer', 'project-photo-viewer');
    if (opener?.isConnected) opener.focus();
    opener = null;
    images = [];
  });
})();
