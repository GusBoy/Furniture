import { ERROR_LOG_URL } from './config.js';

function post(payload) {
  try {
    fetch(ERROR_LOG_URL, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json; charset=utf-8' },
      body: JSON.stringify(payload),
      keepalive: true,
    }).catch(() => {});
  } catch { /* reporting must never break the page */ }
}

/** Errors of the data loading and of the client go to the same log. */
export function reportError(error, context) {
  post({
    url: window.location.href,
    message: `[${(context && context.stage) || 'load'}] ${(error && error.message) || error}`,
    lineno: 0,
  });
}

/** Reports script errors thrown by this file only, never the theme's. */
export function installErrorReporting() {
  window.addEventListener('error', (e) => {
    if (typeof e.filename === 'string' && (e.filename.includes('filterOrangeApp') || e.filename.includes('orange-filters'))) {
      post({ url: e.filename, message: e.message, lineno: e.lineno });
    }
  });
}
