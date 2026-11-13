// The color of a Color facet value, found by its name. Pure: the browser's CSS.supports is passed in.

/** Furniture color names that are not CSS colors (or whose CSS color looks wrong). */
const FURNITURE_COLORS = {
  'warm gray': '#a8a29e', 'warm grey': '#a8a29e', 'cool gray': '#9ca3a8', 'cool grey': '#9ca3a8',
  'light gray': '#d3d3d3', 'light grey': '#d3d3d3', 'dark gray': '#555555', 'dark grey': '#555555',
  'light brown': '#b5835a', 'dark brown': '#5c4033', 'medium brown': '#8b5e3c',
  'off white': '#f5f3ec', 'off-white': '#f5f3ec', whitewash: '#f4f1ea', cream: '#fffdd0',
  sand: '#c2b280', natural: '#d2b48c', oak: '#c19a6b', walnut: '#5c4033', espresso: '#3c2415', mocha: '#6f4e37',
  cappuccino: '#a67b5b', cherry: '#7b2d26', honey: '#d9a441', driftwood: '#a49a87', stone: '#b2aca0', taupe: '#8b8589',
  brass: '#b5a642', bronze: '#cd7f32', chrome: '#c0c0c0', nickel: '#a8a8a8', pewter: '#8e9196', copper: '#b87333',
  'antique white': '#faebd7', champagne: '#f7e7ce', charcoal: '#36454f', tan: '#d2b48c', camel: '#c19a6b',
};

const NOT_COLORS = new Set(['inherit', 'initial', 'unset', 'revert', 'currentcolor', 'transparent', 'none', 'auto']);
const defaultSupports = (prop, value) => Boolean(globalThis.CSS && typeof globalThis.CSS.supports === 'function' && globalThis.CSS.supports(prop, value));

function colorOfPart(part, supports) {
  const text = part.trim().toLowerCase().replace(/\s+/g, ' ');
  if (!text) return null;
  if (FURNITURE_COLORS[text]) return FURNITURE_COLORS[text];
  const css = (candidate) => (candidate && !NOT_COLORS.has(candidate) && /^[a-z]+$/.test(candidate) && supports('color', candidate) ? candidate : null);
  const joined = css(text.replace(/ /g, ''));
  if (joined) return joined;
  const last = text.split(' ').pop();
  return FURNITURE_COLORS[last] || css(last);
}

/**
 * @param {string} name a Color value, e.g. "Antique White" or "Light Brown/White"
 * @param {(prop: string, value: string) => boolean} [supports] defaults to the browser's CSS.supports
 * @returns {string[] | null} the CSS colors (one per recognized part, without repeats), null when no part is recognized
 */
export function colorOf(name, supports = defaultSupports) {
  const colors = [];
  for (const part of String(name).split(/\/|,|&|\band\b/i)) {
    const color = colorOfPart(part, supports);
    if (color && !colors.includes(color)) colors.push(color);
  }
  return colors.length ? colors : null;
}

/** The CSS background of a swatch: a flat color, or a diagonal split for two or more colors. */
export function swatchBackground(colors) {
  if (colors.length === 1) return colors[0];
  const step = 100 / colors.length;
  return `linear-gradient(135deg, ${colors.map((c, i) => `${c} ${i * step}% ${(i + 1) * step}%`).join(', ')})`;
}
