// "Show More" dialog: every value of one facet with a search box.
import { ASSETS_PATH } from '../config.js';
import { displayName } from '../engine/facets.js';
import { esc, qs } from './dom.js';
import { t } from './text.js';
import { facetLabel } from '../engine/facetrules.js';

export function buildModal() {
  document.body.insertAdjacentHTML('beforeend', `<div><div class="modal-login"><div class="modal-box"><div class="modal-body">
    <div style="display:flex; justify-content:flex-end; width:20px; height:20px; padding:0;"><img class="modal-close" data-action="modal-close" style="width:20px; height:20px;" src="${window.location.origin}${ASSETS_PATH}/close_icon.png"></div>
    <div><div style="max-height: 624.3px; margin-top:0px;"><div id="modalName"></div>
    <input class="form-input" id="modalSerch" type="search" placeholder="${esc(t('Search'))}">
    <br><ul class="navList facetedSearch-optionColumns" style="padding-left:20px;" id="modalUL"></ul></div></div></div></div></div></div>`);
}

/** Lists the values of `facet` (see computeView) that match the search box. */
export function renderModalList(facet) {
  const needle = qs('#modalSerch').value.toLowerCase();
  qs('#modalName').textContent = facetLabel(facet.name);
  qs('#modalUL').innerHTML = facet.values
    .filter((v) => v.count > 0 && v.name.toLowerCase().includes(needle))
    .map((v) => `<li class="navList-item"><a class="navList-action addItemToList${v.checked ? ' is-active' : ''}" rel="nofollow" data-facet="${esc(facet.name)}" data-value="${esc(v.name)}" data-faceted-search-facet="">${esc(displayName(facet.name, v.name).replaceAll('/', '-'))}<span>(${v.count})</span></a></li>`)
    .join('');
}

export function openModal() {
  const modal = qs('.modal-login');
  modal.style.display = 'flex';
  setTimeout(() => modal.classList.add('open'), 10);
}

export function closeModal() {
  const modal = qs('.modal-login');
  modal.classList.remove('open');
  qs('#modalSerch').value = '';
  setTimeout(() => { modal.style.display = 'none'; }, 50);
}
