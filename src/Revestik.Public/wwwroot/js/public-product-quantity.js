/* FINAL-UX-03C / D3: optional product-detail quantity controls.
   The existing cart form, validation and submit handler remain authoritative. */
(() => {
  'use strict';
  const selector = '.product-detail-page [data-product-quantity]';
  function enhance() {
    for (const control of document.querySelectorAll(selector)) {
      if (!control.querySelector('input[name="quantity"]')) continue;
      control.classList.add('is-enhanced');
      for (const button of control.querySelectorAll('[data-product-quantity-step]')) button.hidden = false;
    }
  }
  document.addEventListener('click', event => {
    const button = event.target instanceof Element ? event.target.closest('[data-product-quantity-step]') : null;
    const control = button?.closest(selector);
    const input = control?.querySelector('input[name="quantity"]');
    if (!input || button.hidden || button.disabled) return;
    const direction = Number(button.dataset.productQuantityStep);
    if (direction !== -1 && direction !== 1) return;
    if (!input.checkValidity()) { input.reportValidity(); return; }
    // Integer thousandths avoid floating-point drift and retain the cart's 0.001 precision.
    const current = Math.round(input.valueAsNumber * 1000);
    const next = Math.max(1, Math.min(10000000, current + direction * 1000));
    if (next === current) return;
    input.value = String(next / 1000);
    input.dispatchEvent(new Event('input', { bubbles: true }));
    input.dispatchEvent(new Event('change', { bubbles: true }));
  });
  document.addEventListener('enhancedload', enhance);
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', enhance, { once: true });
  else enhance();
})();
