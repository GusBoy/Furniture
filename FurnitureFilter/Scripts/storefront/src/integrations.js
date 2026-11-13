// Store-specific scripts that must run again when the client draws new product cards.
import { qsa } from './view/dom.js';

/** Affirm scans the page once on load: put its script tag back to make it scan the new cards. */
function reloadAffirm() {
  const tags = qsa('script[src*="/affirm.js"]');
  const tag = tags.at(-1);
  if (!tag) return;
  const src = tag.getAttribute('src');
  tag.remove();
  const script = document.createElement('script');
  script.type = 'text/javascript';
  script.src = src;
  document.head.appendChild(script);
}

const toNumber = (text) => Number(text.replace(/[$,\s]/g, ''));

// [minimum price, months, how the payment is worked out and worded]; the first row whose minimum is passed wins
const FINANCING = [
  [1998.99, 36, (price, months) => `$ ${(price / months).toFixed(2)} / month for ${months} Months`],
  [498.99, 12, (price, months) => `$ ${(price * 0.04).toFixed(2)} Min. Payment /${months} Months`],
  [298.99, 6, (price, months) => `$ ${(price * 0.05).toFixed(2)} Min. Payment /${months} Months`],
];
const TEMPUR_MONTHS = 60;

function financingLine(card, price) {
  const brand = card.querySelector('p.card-text[data-test-info-type="brandName"]')?.textContent || '';
  const name = (card.querySelector('h3.card-title')?.textContent || '').toUpperCase();
  if (brand.includes('Tempur Pedic') && name.includes('MATTRESS')) {
    return `$ ${(price / TEMPUR_MONTHS).toFixed(2)} / month for ${TEMPUR_MONTHS} Months`;
  }
  const row = FINANCING.find(([min]) => price > min);
  return row ? row[2](price, row[1]) : '';
}

/** completesuitefurniture.com shows the sale price with a financing line instead of the theme's price block. */
function showFinancing() {
  if (!window.location.href.includes('completesuitefurniture')) return;
  for (const block of qsa('div.productView-price, div.card-text[data-test-info-type="price"]')) {
    if (block.nextElementSibling?.id === 'newPrice') continue;
    const retail = block.querySelector('span.price--rrp')?.textContent.replace(/[$,\s]/g, '') || '';
    const saleParts = (block.querySelector('span.price--withoutTax')?.textContent || '').split('-');
    const price = toNumber(saleParts[saleParts.length - 1]);
    const card = block.closest('article.card') || document;
    const line = financingLine(card, price);
    block.style.display = 'none';
    const was = retail ? '<span style="text-decoration: line-through; padding-right: 10px;"> $&nbsp;' + retail + '</span>&nbsp;' : '';
    const monthly = line ? '<br>OR <span style="color: red;">' + line + '</span>' : '';
    block.insertAdjacentHTML('afterend', `<div id="newPrice">${was}<span><strong>$&nbsp;${price}</strong></span>${monthly}</div>`);
  }
}

export function afterCardsLoaded() {
  showFinancing();
  reloadAffirm();
}
