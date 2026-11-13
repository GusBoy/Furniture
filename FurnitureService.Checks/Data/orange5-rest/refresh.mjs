// Read-only GET requests to the REST Admin API of orange5. Saves the answers the generator reads (categories, brands, products of five
// category subtrees) as check data. The token is read from the store's XML in the repository and is never printed or saved.
//   node refresh.mjs <dir with categories.json and brands.json of a full /v3/catalog/categories and /brands read> <output dir>
// (the first two files are produced the same way: GET /v3/catalog/categories?limit=250&page=N and /brands, all pages, visible categories kept)
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
const xml = readFileSync('C:/Projects/Furniture/Furniture/FurnitureService/BigcommerceSettiing/BigcommerceSettiingOrange.xml', 'utf8');
const entry = xml.split('<BigcommerceSetting>').find((e) => /<StoreId>v6qnks6i43<\/StoreId>/.test(e));
const token = /<AccessToken>([^<]+)<\/AccessToken>/.exec(entry)[1];
const [fromDir, outDir] = process.argv.slice(2);
mkdirSync(outDir, { recursive: true });
const base = 'https://api.bigcommerce.com/stores/v6qnks6i43/v3/catalog';
async function get(path) {
  for (let attempt = 0; attempt < 6; attempt++) {
    const r = await fetch(`${base}/${path}`, { headers: { 'X-Auth-Token': token, Accept: 'application/json' } });
    if (r.status === 429) { await new Promise((res) => setTimeout(res, Number(r.headers.get('x-rate-limit-time-reset-ms') ?? 1000) + 100)); continue; }
    if (!r.ok) throw new Error(`${path}: HTTP ${r.status}`);
    return r.json();
  }
  throw new Error('rate limited');
}
const DROP = ['description', 'page_title', 'meta_keywords', 'meta_description', 'search_keywords', 'related_products', 'layout_file', 'warranty',
  'bin_picking_number', 'upc', 'mpn', 'gtin', 'availability_description', 'preorder_message', 'preorder_release_date', 'gift_wrapping_options_list',
  'open_graph_type', 'open_graph_title', 'open_graph_description', 'open_graph_use_meta_description', 'open_graph_use_product_name', 'open_graph_use_image',
  'bulk_pricing_rules', 'videos', 'variants', 'product_tax_code', 'option_set_display', 'cost_price', 'map_price', 'fixed_cost_shipping_price', 'base_variant_id',
  'price_hidden_label', 'date_created', 'date_modified', 'view_count', 'reviews_rating_sum', 'reviews_count'];
const prune = (p) => {
  const row = { ...p };
  for (const k of DROP) delete row[k];
  // the generator reads one picture per product: the thumbnail, else the first by order; keep those two, and only the fields it reads
  const imgs = p.images ?? [];
  const thumb = imgs.find((i) => i.is_thumbnail && i.url_standard);
  const first = [...imgs].filter((i) => i.url_standard).sort((a, b) => a.sort_order - b.sort_order)[0];
  row.images = [...new Set([thumb, first].filter(Boolean))].map(({ id, is_thumbnail, sort_order, url_standard }) => ({ id, is_thumbnail, sort_order, url_standard }));
  return row;
};

const all = JSON.parse(readFileSync(`${fromDir}/categories.json`, 'utf8'));
const brands = JSON.parse(readFileSync(`${fromDir}/brands.json`, 'utf8'));
const visible = all.filter((c) => c.is_visible);
const keepCat = ({ id, parent_id, name, is_visible, custom_url, sort_order }) => ({ id, parent_id, name, is_visible, custom_url, sort_order });
const targets = ['/bedroom/bedroom-sets/king', '/living-room', '/dining-room/dining-tables', '/bedroom/headboards', '/home-accents/bedding'];
const byPath = (p) => visible.find((c) => (c.custom_url?.url ?? '').replace(/\/$/, '') === p);
const subtree = (root) => { const out = [root]; for (let i = 0; i < out.length; i++) out.push(...visible.filter((c) => c.parent_id === out[i].id)); return out; };

const needed = new Map();
for (const t of targets) for (const c of subtree(byPath(t))) needed.set(c.id, c);
const products = {};
let n = 0;
for (const c of needed.values()) {
  const rows = [];
  for (let page = 1; ; page++) {
    const body = await get(`products?include=options,custom_fields,images&is_visible=true&categories:in=${c.id}&page=${page}&limit=50`);
    rows.push(...body.data.map(prune));
    if (body.meta.pagination.current_page >= body.meta.pagination.total_pages) break;
  }
  products[c.id] = rows; n += rows.length;
}
writeFileSync(`${outDir}/categories.json`, JSON.stringify(visible.map(keepCat), null, 0));
writeFileSync(`${outDir}/brands.json`, JSON.stringify(brands.map(({ id, name, custom_url }) => ({ id, name, custom_url })), null, 0));
writeFileSync(`${outDir}/products.json`, JSON.stringify({ targets, products }));
console.log('categories', needed.size, 'product rows', n);
