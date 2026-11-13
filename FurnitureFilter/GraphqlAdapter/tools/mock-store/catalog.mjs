// A small deterministic store for the local stub: same data on every start, so tests can assert exact numbers.
//
//   Bedroom (1)        94 products = Beds 34 + Dressers 60      (parent: products of its subcategories count)
//     Beds (2)         34   small: one listing
//     Dressers (3)     60   medium: two pages
//   Living Room (4)   829 products = Sofas 400 + Chairs 429     (big: loaded in parallel price ranges)
//     Sofas (5), Chairs (6)
//   Empty (7)          0

export const CATEGORIES = [
  { id: 1, name: 'Bedroom', path: '/bedroom/', parent: null },
  { id: 2, name: 'Beds', path: '/bedroom/beds/', parent: 1, count: 34, noun: 'Bed' },
  { id: 3, name: 'Dressers', path: '/bedroom/dressers/', parent: 1, count: 60, noun: 'Dresser' },
  { id: 4, name: 'Living Room', path: '/living-room/', parent: null },
  { id: 5, name: 'Sofas', path: '/living-room/sofas/', parent: 4, count: 400, noun: 'Sofa' },
  { id: 6, name: 'Chairs', path: '/living-room/chairs/', parent: 4, count: 429, noun: 'Chair' },
  { id: 7, name: 'Empty', path: '/empty/', parent: null, count: 0, noun: 'Thing' },
];

const ADJECTIVES = ['Oak', 'Velvet', 'Modern', 'Classic'];
const COLORS = ['Red', 'Blue', 'Green'];
const SIZES = ['Twin', 'Full', 'Queen'];

const byId = new Map(CATEGORIES.map((c) => [c.id, c]));
const ancestors = (category) => (category.parent ? [byId.get(category.parent), ...ancestors(byId.get(category.parent))] : []);
const subtree = (id) => [id, ...CATEGORIES.filter((c) => c.parent === id).flatMap((c) => subtree(c.id))];

function buildProducts() {
  const products = [];
  let id = 0;
  for (const category of CATEGORIES.filter((c) => c.count)) {
    for (let i = 0; i < category.count; i++) {
      id++;
      const price = 10 + ((id * 37) % 900);
      products.push({
        id,
        leaf: category.id,
        name: `${ADJECTIVES[id % ADJECTIVES.length]} ${category.noun} ${id}`,
        sku: `SKU${id}`,
        price,
        color: COLORS[id % COLORS.length],
        dimensions: id % 3 === 0 ? `${30 + (id % 5)}"W x 20"D x 40"H` : null,
        sizes: category.noun === 'Bed' ? SIZES : null,
      });
    }
  }
  return products;
}

export const PRODUCTS = buildProducts();

/** Products a category lists the way the platform does: its own plus those of every subcategory. */
export function productsOfCategory(categoryId) {
  const ids = new Set(subtree(categoryId));
  return PRODUCTS.filter((p) => ids.has(p.leaf));
}

export const categoryByPath = (path) => CATEGORIES.find((c) => c.path.replace(/\/+$/, '') === String(path).replace(/\/+$/, '')) ?? null;
export const categoryById = (id) => byId.get(id) ?? null;

const list = (nodes) => ({ pageInfo: { hasNextPage: false }, edges: nodes.map((node) => ({ node })) });

/** A product as the Storefront API returns it, in the shape the adapter's PRODUCT_NODE asks for. */
export function toNode(p) {
  const leaf = byId.get(p.leaf);
  const cats = [leaf, ...ancestors(leaf)].map((c) => ({ entityId: c.id, name: c.name, path: c.path }));
  const money = { value: p.price };
  return {
    entityId: p.id,
    sku: p.sku,
    name: p.name,
    path: `/${p.name.toLowerCase().replace(/\s+/g, '-')}/`,
    brand: { entityId: 1, name: 'Acme' },
    defaultImage: { url: `https://cdn.example.test/${p.id}.jpg` },
    prices: { price: money, basePrice: money, salePrice: null, retailPrice: null },
    width: null, height: null, depth: null, weight: null,
    categories: list(cats),
    customFields: list([
      { name: 'Color', value: p.color },
      ...(p.dimensions ? [{ name: 'Dimensions', value: p.dimensions }] : []),
    ]),
    productOptions: list(p.sizes
      ? [{ __typename: 'MultipleChoiceOption', displayName: 'Size', isVariantOption: true, values: list(p.sizes.map((label) => ({ label }))) }]
      : []),
    variants: list([{ prices: { price: money } }]),
  };
}
