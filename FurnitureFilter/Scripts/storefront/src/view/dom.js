export const qs = (selector, root = document) => root.querySelector(selector);
export const qsa = (selector, root = document) => Array.from(root.querySelectorAll(selector));

const ESCAPES = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
export const esc = (text) => String(text).replace(/[&<>"']/g, (c) => ESCAPES[c]);

/** Name without spaces, for element ids. */
export const slug = (text) => String(text).replace(/\s+/g, '');

export const show = (el, display = '') => { if (el) el.style.display = display; };
export const hide = (el) => { if (el) el.style.display = 'none'; };

export function addStyle(css) {
  const style = document.createElement('style');
  style.textContent = css;
  document.head.appendChild(style);
}

/** One listener on `root` for every current and future element matching `selector`. */
export function delegate(root, type, selector, handler) {
  root.addEventListener(type, (event) => {
    const el = event.target instanceof Element ? event.target.closest(selector) : null;
    if (el && root.contains(el)) handler(event, el);
  });
}
